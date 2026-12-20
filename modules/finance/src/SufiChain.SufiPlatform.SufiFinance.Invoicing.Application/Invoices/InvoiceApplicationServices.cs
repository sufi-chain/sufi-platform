using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

[Authorize(SufiFinanceInvoicingPermissions.Default)]
public class InvoiceAppService : SufiApplicationService, IInvoiceAppService
{
    private readonly IInvoiceRepository _repository;
    private readonly IPaymentAppService _payments;
    private readonly IWalletQueryIntegrationService _walletQuery;
    private readonly IWalletFundsIntegrationService _walletFunds;
    private readonly IInvoiceFxRepricer _fxRepricer;
    private readonly IGuidGenerator _guids;

    public InvoiceAppService(
        IInvoiceRepository repository,
        IPaymentAppService payments,
        IWalletQueryIntegrationService walletQuery,
        IWalletFundsIntegrationService walletFunds,
        IInvoiceFxRepricer fxRepricer,
        IGuidGenerator guids)
    {
        _repository = repository;
        _payments = payments;
        _walletQuery = walletQuery;
        _walletFunds = walletFunds;
        _fxRepricer = fxRepricer;
        _guids = guids;
    }

    public virtual async Task<PagedResultDto<InvoiceDto>> GetListAsync(GetInvoicesInput input)
    {
        var userId = CurrentUser.Id!.Value;
        var invoices = await _repository.GetListAsync(userId, input.Filter, input.Status, input.CurrencyCode,
            input.SkipCount, input.MaxResultCount, input.Sorting);
        var items = invoices.Select(InvoiceMapping.Map).ToList();
        await MarkResumableManualTransfersAsync(items);
        return new PagedResultDto<InvoiceDto>(
            await _repository.GetCountAsync(userId, input.Filter, input.Status, input.CurrencyCode),
            items);
    }

    private async Task MarkResumableManualTransfersAsync(List<InvoiceDto> items)
    {
        var ids = items
            .Where(item => item.Status == InvoiceStatus.WaitingForPayment && item.PaymentRequestId.HasValue)
            .Select(item => item.PaymentRequestId!.Value)
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var open = await _payments.GetResumableManualTransferIdsAsync(ids) ?? [];
        var openIds = open.ToHashSet();
        foreach (var item in items)
        {
            item.CanContinueManualTransfer = item.PaymentRequestId.HasValue && openIds.Contains(item.PaymentRequestId.Value);
        }
    }

    public virtual async Task<InvoiceDto> GetAsync(Guid id) =>
        InvoiceMapping.Map(await GetOwnedAsync(id));

    public virtual async Task<InvoicePaymentOptionsDto> GetPaymentOptionsAsync(Guid id)
    {
        var invoice = await GetOwnedAsync(id);
        EnsureReadyForNewPayment(invoice);
        var wallet = await _walletQuery.FindAsync("User", invoice.CustomerUserId.ToString(), invoice.CurrencyCode);
        return new InvoicePaymentOptionsDto
        {
            InvoiceId = invoice.Id,
            Amount = invoice.TotalAmount,
            CurrencyCode = invoice.CurrencyCode,
            WalletAvailable = wallet?.AvailableBalance >= invoice.TotalAmount,
            WalletBalance = wallet?.AvailableBalance ?? 0,
            Gateways = await _payments.GetCompatibleGatewaysAsync(invoice.CurrencyCode)
        };
    }

    public virtual async Task<PaymentDto> PayWithGatewayAsync(Guid id, PayInvoiceWithGatewayDto input)
    {
        var invoice = await GetOwnedAsync(id);
        if (invoice.PaymentAttempts.FirstOrDefault(item => item.IdempotencyKey == input.IdempotencyKey) is { } existing)
        {
            if (existing.Method != InvoicePaymentMethod.Gateway || !existing.PaymentRequestId.HasValue)
                throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentAttemptConflict);
            return await _payments.GetAsync(existing.PaymentRequestId.Value);
        }
        EnsureReadyForNewPayment(invoice);
        await _fxRepricer.RepricePendingAsync(invoice);
        await _repository.UpdateAsync(invoice, autoSave: true);
        var payment = await _payments.CreateAsync(new CreatePaymentDto
        {
            Amount = invoice.TotalAmount,
            CurrencyCode = invoice.CurrencyCode,
            GatewayConfigId = input.GatewayConfigId,
            IdempotencyKey = $"invoice:{invoice.Id}:{input.IdempotencyKey}",
            LinkedEntityType = "Invoice",
            LinkedEntityId = invoice.Id,
            PayerRedirectUri = input.PayerRedirectUri
        });
        invoice.BeginGatewayPayment(_guids.Create(), payment.Id, payment.ProviderKey, input.IdempotencyKey, Clock.Now);
        await _repository.UpdateAsync(invoice, autoSave: true);
        return payment;
    }

    public virtual async Task<InvoiceDto> PayWithWalletAsync(Guid id, PayInvoiceWithWalletDto input)
    {
        var invoice = await GetOwnedAsync(id);
        if (invoice.PaymentAttempts.FirstOrDefault(item => item.IdempotencyKey == input.IdempotencyKey) is { } existing)
        {
            if (existing.Method != InvoicePaymentMethod.Wallet || !existing.WalletEntryId.HasValue)
                throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentAttemptConflict);
            return InvoiceMapping.Map(invoice);
        }
        EnsureReadyForNewPayment(invoice);
        await _fxRepricer.RepricePendingAsync(invoice);
        await _repository.UpdateAsync(invoice, autoSave: true);

        var result = await _walletFunds.DebitAsync(new WalletOperationDto
        {
            OwnerType = "User",
            OwnerId = invoice.CustomerUserId.ToString(),
            CurrencyCode = invoice.CurrencyCode,
            Amount = invoice.TotalAmount,
            IdempotencyKey = $"invoice:{invoice.Id}:{input.IdempotencyKey}",
            SourceType = "Invoice",
            SourceId = invoice.Id.ToString(),
            Description = invoice.InvoiceNumber
        });
        if (!result.EntryId.HasValue)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentAttemptConflict);
        invoice.RecordWalletPayment(_guids.Create(), result.EntryId.Value, input.IdempotencyKey, Clock.Now, _guids.Create());
        await _repository.UpdateAsync(invoice, autoSave: true);
        return InvoiceMapping.Map(invoice);
    }

    protected virtual async Task<Invoice> GetOwnedAsync(Guid id)
    {
        var invoice = await _repository.GetAsync(id, includeDetails: true);
        if (invoice.CustomerUserId != CurrentUser.Id!.Value)
            throw new EntityNotFoundException(typeof(Invoice), id);
        return invoice;
    }

    private static void EnsurePayable(Invoice invoice)
    {
        if (invoice.Status is not (InvoiceStatus.Pending or InvoiceStatus.WaitingForPayment))
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotPayable);
    }

    private void EnsureReadyForNewPayment(Invoice invoice)
    {
        if (invoice.DueDate.HasValue && invoice.DueDate.Value <= Clock.Now)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotPayable);
        if (invoice.Status != InvoiceStatus.Pending)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotPayable);
    }
}

[Authorize(SufiFinanceInvoicingPermissions.Admin)]
public class AdminInvoiceAppService : SufiApplicationService, IAdminInvoiceAppService
{
    private readonly IInvoiceRepository _repository;
    private readonly IGuidGenerator _guids;
    private readonly InvoiceVatSettingsReader _vatSettings;

    public AdminInvoiceAppService(
        IInvoiceRepository repository,
        IGuidGenerator guids,
        InvoiceVatSettingsReader vatSettings)
    {
        _repository = repository;
        _guids = guids;
        _vatSettings = vatSettings;
    }

    public virtual async Task<PagedResultDto<InvoiceDto>> GetListAsync(GetInvoicesInput input)
    {
        var invoices = await _repository.GetListAsync(input.CustomerUserId, input.Filter, input.Status,
            input.CurrencyCode, input.SkipCount, input.MaxResultCount, input.Sorting);
        var items = invoices.Select(InvoiceMapping.Map).ToList();
        await ApplyCustomerNamesAsync(items);
        return new PagedResultDto<InvoiceDto>(
            await _repository.GetCountAsync(input.CustomerUserId, input.Filter, input.Status, input.CurrencyCode),
            items);
    }

    public virtual async Task<InvoiceDto> GetAsync(Guid id) =>
        InvoiceMapping.Map(await _repository.GetAsync(id, includeDetails: true));

    [Authorize(SufiFinanceInvoicingPermissions.Create)]
    public virtual async Task<InvoiceDto> CreateAsync(CreateInvoiceDto input)
    {
        var id = _guids.Create();
        var invoice = new Invoice(id, CurrentTenant.Id, CreateInvoiceNumber(id), input.CustomerUserId,
            input.CurrencyCode, input.Description, input.DueDate, input.Notes, input.ExternalReference);
        var vat = await _vatSettings.ReadAsync();
        invoice.ReplaceLines(CreateLines(id, input.LineItems), vat.Enabled, vat.Percent);
        await _repository.InsertAsync(invoice, autoSave: true);
        return InvoiceMapping.Map(invoice);
    }

    [Authorize(SufiFinanceInvoicingPermissions.Create)]
    public virtual async Task<InvoiceDto> UpdateAsync(Guid id, UpdateInvoiceDto input)
    {
        var invoice = await _repository.GetAsync(id, includeDetails: true);
        invoice.UpdateDetails(input.CustomerUserId, input.CurrencyCode, input.Description, input.DueDate,
            input.Notes, input.ExternalReference);
        var vat = await _vatSettings.ReadAsync();
        invoice.ReplaceLines(CreateLines(id, input.LineItems), vat.Enabled, vat.Percent);
        await _repository.UpdateAsync(invoice, autoSave: true);
        return InvoiceMapping.Map(invoice);
    }

    [Authorize(SufiFinanceInvoicingPermissions.ManageLifecycle)]
    public virtual async Task<InvoiceDto> IssueAsync(Guid id)
    {
        var invoice = await _repository.GetAsync(id, includeDetails: true);
        var vat = await _vatSettings.ReadAsync();
        invoice.Issue(_guids.Create(), Clock.Now, vat.Enabled, vat.Percent);
        await _repository.UpdateAsync(invoice, autoSave: true);
        return InvoiceMapping.Map(invoice);
    }

    [Authorize(SufiFinanceInvoicingPermissions.ManageLifecycle)]
    public virtual async Task<InvoiceDto> CancelAsync(Guid id, CancelInvoiceDto input)
    {
        var invoice = await _repository.GetAsync(id, includeDetails: true);
        invoice.Cancel(input.Reason, Clock.Now, _guids.Create());
        await _repository.UpdateAsync(invoice, autoSave: true);
        return InvoiceMapping.Map(invoice);
    }

    [Authorize(SufiFinanceInvoicingPermissions.Create)]
    public virtual async Task DeleteDraftAsync(Guid id)
    {
        var invoice = await _repository.GetAsync(id);
        invoice.DeleteDraft();
        await _repository.DeleteAsync(invoice, autoSave: true);
    }

    private async Task ApplyCustomerNamesAsync(List<InvoiceDto> items)
    {
        var users = LazyServiceProvider.LazyGetService<IIdentityUserRepository>();
        if (users == null || items.Count == 0)
        {
            return;
        }

        var ids = items.Select(item => item.CustomerUserId).Distinct().ToList();
        var found = await users.GetListByIdsAsync(ids);
        var names = found.ToDictionary(user => user.Id, DisplayName);
        foreach (var item in items)
        {
            if (names.TryGetValue(item.CustomerUserId, out var name))
            {
                item.CustomerDisplayName = name;
            }
        }
    }

    private static string DisplayName(IdentityUser user)
    {
        var full = string.Join(' ', new[] { user.Name, user.Surname }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return string.IsNullOrWhiteSpace(full) ? user.UserName : full;
    }

    protected virtual IEnumerable<InvoiceLineItem> CreateLines(Guid invoiceId, IEnumerable<CreateInvoiceLineItemDto> lines) =>
        lines.Select((line, index) => new InvoiceLineItem(
            _guids.Create(),
            invoiceId,
            line.Description,
            line.Quantity,
            line.UnitPrice,
            line.TaxRate,
            line.ProductCode,
            line.Unit,
            index,
            line.OriginalCurrencyCode,
            line.OriginalUnitPrice));

    /// <summary>
    /// Gregorian UTC date from the clock. The request culture's calendar is not used. Existing numbers stay as stored.
    /// </summary>
    protected virtual string CreateInvoiceNumber(Guid id) =>
        $"INV-{Clock.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{id.ToString("N")[..8].ToUpperInvariant()}";
}

internal static class InvoiceMapping
{
    internal static InvoiceDto Map(Invoice invoice) => new()
    {
        Id = invoice.Id,
        InvoiceNumber = invoice.InvoiceNumber,
        CustomerUserId = invoice.CustomerUserId,
        CurrencyCode = invoice.CurrencyCode,
        Description = invoice.Description,
        Notes = invoice.Notes,
        ExternalReference = invoice.ExternalReference,
        DueDate = invoice.DueDate,
        Status = invoice.Status,
        Subtotal = invoice.Subtotal,
        TaxAmount = invoice.TaxAmount,
        TotalAmount = invoice.TotalAmount,
        PaymentRequestId = invoice.PaymentRequestId,
        WalletEntryId = invoice.WalletEntryId,
        PaidAt = invoice.PaidAt,
        VatEnabledAtIssue = invoice.VatEnabledAtIssue,
        VatPercentAtIssue = invoice.VatPercentAtIssue,
        RefundDue = invoice.RefundDue,
        OrphanedPaymentRequestId = invoice.OrphanedPaymentRequestId,
        OrphanedPaymentAmount = invoice.OrphanedPaymentAmount,
        LineItems = invoice.LineItems.OrderBy(item => item.SortOrder).Select(item => new InvoiceLineItemDto
        {
            Id = item.Id,
            Description = item.Description,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            TaxRate = item.TaxRate,
            Subtotal = item.Subtotal,
            TaxAmount = item.TaxAmount,
            TotalAmount = item.TotalAmount,
            ProductCode = item.ProductCode,
            Unit = item.Unit,
            SortOrder = item.SortOrder,
            OriginalCurrencyCode = item.OriginalCurrencyCode,
            OriginalUnitPrice = item.OriginalUnitPrice,
            FxRate = item.FxRate
        }).ToList(),
        PaymentAttempts = invoice.PaymentAttempts.OrderByDescending(item => item.OccurredAt).Select(item => new InvoicePaymentAttemptDto
        {
            Id = item.Id,
            Method = item.Method,
            PaymentRequestId = item.PaymentRequestId,
            WalletEntryId = item.WalletEntryId,
            ProviderKey = item.ProviderKey,
            Succeeded = item.Succeeded,
            FailureReason = item.FailureReason,
            OccurredAt = item.OccurredAt,
            FxRate = item.FxRate,
            OriginalCurrencyCode = item.OriginalCurrencyCode,
            OriginalAmount = item.OriginalAmount,
            SettledAmount = item.SettledAmount
        }).ToList()
    };
}
