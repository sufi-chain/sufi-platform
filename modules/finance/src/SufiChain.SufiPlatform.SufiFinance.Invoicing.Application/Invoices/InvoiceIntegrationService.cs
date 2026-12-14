using SufiChain.SufiPlatform.SufiFinance.Currencies;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class InvoiceIntegrationService : ApplicationService, IInvoiceIntegrationService
{
    private static readonly TimeSpan IssuanceLockTimeout = TimeSpan.FromSeconds(30);

    private readonly IInvoiceRepository _repository;
    private readonly ISufiFinanceCurrencyRepository _currencies;
    private readonly IGuidGenerator _guids;
    private readonly IAbpDistributedLock _distributedLock;
    private readonly InvoiceVatSettingsReader _vatSettings;

    public InvoiceIntegrationService(
        IInvoiceRepository repository,
        ISufiFinanceCurrencyRepository currencies,
        IGuidGenerator guids,
        IAbpDistributedLock distributedLock,
        InvoiceVatSettingsReader vatSettings)
    {
        _repository = repository;
        _currencies = currencies;
        _guids = guids;
        _distributedLock = distributedLock;
        _vatSettings = vatSettings;
    }

    public virtual async Task<EnsureIssuedInvoiceResultDto> EnsureIssuedAsync(
        EnsureIssuedInvoiceDto input,
        CancellationToken cancellationToken = default)
    {
        var externalReference = Check.NotNullOrWhiteSpace(
            input.ExternalReference,
            nameof(input.ExternalReference),
            SufiFinanceInvoicingConsts.ExternalReferenceLength);
        var currencyCode = Check.NotNullOrWhiteSpace(
                input.CurrencyCode,
                nameof(input.CurrencyCode),
                SufiFinanceInvoicingConsts.CurrencyCodeLength)
            .Trim()
            .ToUpperInvariant();

        var currency = await _currencies.FindByCodeAsync(currencyCode);
        if (currency is null || !currency.IsActive)
        {
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
        }

        var tenantKey = CurrentTenant.Id?.ToString("N") ?? "host";
        await using var lockHandle = await _distributedLock.TryAcquireAsync(
            $"SufiFinance:InvoiceExternalReference:{tenantKey}:{externalReference}",
            IssuanceLockTimeout,
            cancellationToken);
        if (lockHandle is null)
        {
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentAttemptConflict)
                .WithData("ExternalReference", externalReference);
        }

        var existing = await _repository.FindByExternalReferenceAsync(
            externalReference,
            cancellationToken: cancellationToken);
        if (existing is not null)
        {
            EnsureSameRequest(existing, input, currencyCode);
            if (existing.Status == InvoiceStatus.Draft)
            {
                var draftVat = await _vatSettings.ReadAsync(cancellationToken);
                existing.Issue(_guids.Create(), Clock.Now, draftVat.Enabled, draftVat.Percent);
                await _repository.UpdateAsync(
                    existing,
                    autoSave: true,
                    cancellationToken: cancellationToken);
            }

            return Map(existing);
        }

        var id = _guids.Create();
        var invoice = new Invoice(
            id,
            ResolveInvoiceTenantId(input),
            $"INV-{Clock.Now:yyyyMMdd}-{id.ToString("N")[..8].ToUpperInvariant()}",
            input.CustomerUserId,
            currencyCode,
            input.Description,
            input.DueDate,
            null,
            externalReference);
        var vat = await _vatSettings.ReadAsync(cancellationToken);
        invoice.ReplaceLines(input.LineItems.Select((line, index) =>
            new InvoiceLineItem(
                _guids.Create(),
                id,
                line.Description,
                line.Quantity,
                line.UnitPrice,
                line.TaxRate,
                line.ProductCode,
                line.Unit,
                index,
                line.OriginalCurrencyCode,
                line.OriginalUnitPrice)), vat.Enabled, vat.Percent);
        invoice.Issue(_guids.Create(), Clock.Now, vat.Enabled, vat.Percent);
        await _repository.InsertAsync(
            invoice,
            autoSave: true,
            cancellationToken: cancellationToken);
        return Map(invoice);
    }

    public virtual async Task<InvoiceByExternalReferenceDto?> GetByExternalReferenceAsync(
        string externalReference,
        CancellationToken cancellationToken = default)
    {
        var reference = Check.NotNullOrWhiteSpace(
            externalReference,
            nameof(externalReference),
            SufiFinanceInvoicingConsts.ExternalReferenceLength);

        // Uses the standard repository query path so ABP current-tenant data filters apply.
        var invoice = await _repository.FindByExternalReferenceAsync(
            reference,
            includeDetails: false,
            cancellationToken: cancellationToken);

        return invoice is null ? null : MapLookup(invoice);
    }

    public virtual async Task<InvoiceByExternalReferenceDto?> GetByIdAsync(
        Guid invoiceId,
        CancellationToken cancellationToken = default)
    {
        // FindAsync uses the repository data filters, so another tenant's id is a miss.
        var invoice = await _repository.FindAsync(
            invoiceId,
            includeDetails: false,
            cancellationToken: cancellationToken);
        return invoice is null ? null : MapLookup(invoice);
    }

    public virtual async Task<bool> CancelAsync(
        Guid invoiceId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _repository.FindAsync(invoiceId, includeDetails: false, cancellationToken);
        if (invoice is null)
        {
            return false;
        }

        if (CurrentTenant.Id.HasValue && invoice.TenantId != CurrentTenant.Id)
        {
            return false;
        }

        invoice.Cancel(
            Check.NotNullOrWhiteSpace(reason, nameof(reason)),
            Clock.Now,
            GuidGenerator.Create());
        await _repository.UpdateAsync(invoice, autoSave: true, cancellationToken);
        return true;
    }

    /// <summary>
    /// Host callers may name the tenant that should own the invoice. A tenant caller
    /// keeps the current tenant, and cannot write an invoice into another tenant.
    /// </summary>
    protected virtual Guid? ResolveInvoiceTenantId(EnsureIssuedInvoiceDto input)
    {
        if (CurrentTenant.Id is Guid current)
        {
            if (input.TenantId.HasValue && input.TenantId.Value != current)
            {
                throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch)
                    .WithData("TenantId", input.TenantId.Value);
            }

            return current;
        }

        return input.TenantId;
    }

    protected virtual void EnsureSameRequest(
        Invoice invoice,
        EnsureIssuedInvoiceDto input,
        string currencyCode)
    {
        if (invoice.CustomerUserId != input.CustomerUserId ||
            !string.Equals(invoice.CurrencyCode, currencyCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
        }

        // After pay-time FX, Subtotal may differ from the pre-reprice request. Match on
        // product, quantity, and original FX fields (or unit price when no FX).
        var existingLines = invoice.LineItems.OrderBy(item => item.SortOrder).ToList();
        var requested = input.LineItems.ToList();
        if (existingLines.Count != requested.Count)
        {
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
        }

        for (var i = 0; i < requested.Count; i++)
        {
            var line = requested[i];
            var existing = existingLines[i];
            if (!string.Equals(existing.ProductCode, line.ProductCode, StringComparison.Ordinal) ||
                existing.Quantity != line.Quantity)
            {
                throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
            }

            var requestedOriginal = string.IsNullOrWhiteSpace(line.OriginalCurrencyCode)
                ? null
                : line.OriginalCurrencyCode.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(requestedOriginal))
            {
                if (!string.Equals(existing.OriginalCurrencyCode, requestedOriginal, StringComparison.Ordinal) ||
                    existing.OriginalUnitPrice != line.OriginalUnitPrice)
                {
                    throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
                }
            }
            else if (existing.UnitPrice != line.UnitPrice && existing.OriginalUnitPrice != line.UnitPrice)
            {
                throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
            }
        }
    }

    protected virtual EnsureIssuedInvoiceResultDto Map(Invoice invoice) => new()
    {
        InvoiceId = invoice.Id,
        Status = invoice.Status,
        TotalAmount = invoice.TotalAmount,
        CurrencyCode = invoice.CurrencyCode,
        VatEnabledAtIssue = invoice.VatEnabledAtIssue,
        VatPercentAtIssue = invoice.VatPercentAtIssue
    };

    protected virtual InvoiceByExternalReferenceDto MapLookup(Invoice invoice) => new()
    {
        InvoiceId = invoice.Id,
        InvoiceNumber = invoice.InvoiceNumber,
        ExternalReference = invoice.ExternalReference ?? string.Empty,
        Status = invoice.Status,
        TotalAmount = invoice.TotalAmount,
        PaidAmount = invoice.Status == InvoiceStatus.Paid ? invoice.TotalAmount : 0m,
        PaidAt = invoice.PaidAt,
        CurrencyCode = invoice.CurrencyCode,
        DueDate = invoice.DueDate,
        CustomerUserId = invoice.CustomerUserId,
        TenantId = invoice.TenantId,
        PaymentRequestId = invoice.PaymentRequestId
    };
}
