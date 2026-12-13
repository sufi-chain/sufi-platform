using System.Globalization;
using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Settings;
using Volo.Abp.Testing;
using Volo.Abp.Validation;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// #675 / #672: finance settings save through the product setting manager, permission denial goes through
/// the authorization interceptor, and a later rate does not rewrite an invoice already issued.
/// </summary>
public class FinanceSettingsSectionTests : AbpIntegratedTest<FinanceSettingsTestModule>
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) => options.UseAutofac();

    private GrantChecker Permissions => GetRequiredService<GrantChecker>();
    private MemorySettings Store => GetRequiredService<MemorySettings>();
    private IFinanceSettingsAppService Settings => GetRequiredService<IFinanceSettingsAppService>();

    [Fact]
    public async Task GetAsync_NoStoredValue_ReturnsNone()
    {
        using var _ = SignIn();
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);

        var settings = await Settings.GetAsync();

        settings.OrphanedPaymentDisposition.ShouldBe(OrphanedPaymentDispositions.None);
    }

    [Fact]
    public async Task GetAsync_StoredLowercase_ReturnsConstant()
    {
        using var _ = SignIn();
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);
        Store.Seed(SufiFinanceSettings.OrphanedPaymentDisposition, "walletcredit");

        var settings = await Settings.GetAsync();

        settings.OrphanedPaymentDisposition.ShouldBe(OrphanedPaymentDispositions.WalletCredit);
        OrphanedPaymentDispositions.Normalize("REFUNDDUE").ShouldBe(OrphanedPaymentDispositions.RefundDue);
        OrphanedPaymentDispositions.Normalize("  ").ShouldBe(OrphanedPaymentDispositions.None);
        OrphanedPaymentDispositions.Normalize("not-a-disposition").ShouldBe(OrphanedPaymentDispositions.None);
    }

    [Fact]
    public async Task Saving_a_new_rate_leaves_the_issued_invoice_on_the_old_rate()
    {
        Store.Seed(SufiFinanceSettings.VatEnabled, "true");
        Store.Seed(SufiFinanceSettings.VatPercent, "10");
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);

        var reader = Reader();
        var issuedAt = await reader.ReadAsync();
        var issued = Draft(1_000_000m);
        issued.Issue(Guid.NewGuid(), DateTime.UtcNow, issuedAt.Enabled, issuedAt.Percent);

        using (SignIn())
        {
            await Settings.UpdateAsync(new FinanceSettingsDto
            {
                VatEnabled = true,
                VatPercent = 9m,
                DefaultCurrencyCode = "irr",
                DisplayCurrencyCode = "irt",
                AiCreditNegativeGrace = 2.005m
            });
        }

        var nextRate = await reader.ReadAsync();
        var next = Draft(1_000_000m);
        next.Issue(Guid.NewGuid(), DateTime.UtcNow, nextRate.Enabled, nextRate.Percent);

        issued.VatPercentAtIssue.ShouldBe(10m);
        issued.TaxAmount.ShouldBe(100_000m);
        next.VatPercentAtIssue.ShouldBe(9m);
        next.TaxAmount.ShouldBe(90_000m);
        Store.Get(SufiFinanceSettings.VatPercent).ShouldBe("9");
        Store.Get(SufiFinanceSettings.VatEnabled).ShouldBe("true");
        Store.Get(SufiFinanceSettings.DefaultCurrencyCode).ShouldBe("IRR");
        Store.Get(SufiFinanceSettings.DisplayCurrencyCode).ShouldBe("IRT");
        Store.Get(SufiFinanceSettings.AiCreditNegativeGrace).ShouldBe("2.01");
        Store.Provider(SufiFinanceSettings.AiCreditNegativeGrace).ShouldBe("G");
    }

    [Fact]
    public async Task A_tenant_save_does_not_throw_and_leaves_host_grace_unchanged()
    {
        Store.Seed(SufiFinanceSettings.AiCreditNegativeGrace, "2.00");
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);
        var tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        using (SignIn())
        {
            await Settings.UpdateAsync(new FinanceSettingsDto
            {
                VatEnabled = false,
                VatPercent = 8m,
                DefaultCurrencyCode = "usd",
                DisplayCurrencyCode = "eur",
                AiCreditNegativeGrace = 9m
            });
        }

        Store.Get(SufiFinanceSettings.VatPercent).ShouldBe("8");
        Store.Get(SufiFinanceSettings.VatEnabled).ShouldBe("false");
        Store.Get(SufiFinanceSettings.DefaultCurrencyCode).ShouldBe("USD");
        Store.Provider(SufiFinanceSettings.VatPercent).ShouldBe("T");
        Store.Get(SufiFinanceSettings.AiCreditNegativeGrace).ShouldBe("2.00");
        Store.Provider(SufiFinanceSettings.AiCreditNegativeGrace).ShouldBeNull();
    }

    [Fact]
    public async Task A_signed_in_user_without_the_settings_permission_cannot_save()
    {
        Permissions.Clear();
        Store.Clear();

        using (SignIn())
        {
            var granted = await GetRequiredService<IPermissionChecker>().IsGrantedAsync(SufiFinancePermissions.Settings.Manage);
            granted.ShouldBeFalse();
            await Should.ThrowAsync<AbpAuthorizationException>(() => Settings.UpdateAsync(Valid()));
        }

        Store.Get(SufiFinanceSettings.VatPercent).ShouldBeNull();
    }

    [Fact]
    public async Task An_anonymous_caller_is_refused_even_when_the_permission_is_granted()
    {
        Permissions.Clear();
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);

        await Should.ThrowAsync<AbpAuthorizationException>(() => Settings.UpdateAsync(Valid()));
    }

    [Fact]
    public async Task A_percent_outside_zero_to_one_hundred_is_rejected_and_not_stored()
    {
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);
        var input = Valid();
        input.VatPercent = 101m;

        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fa");
        try
        {
            using (SignIn())
            {
                var exception = await Should.ThrowAsync<AbpValidationException>(() => Settings.UpdateAsync(input));
                exception.ValidationErrors.ShouldContain(error => error.MemberNames.Contains(nameof(FinanceSettingsDto.VatPercent)));
                exception.ValidationErrors.ShouldContain(error => error.ErrorMessage == "درصد مالیات باید بین ۰ و ۱۰۰ باشد.");
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        Store.Get(SufiFinanceSettings.VatPercent).ShouldBeNull();
    }

    [Fact]
    public async Task The_host_saves_the_manual_usd_rate_and_its_last_updated_time()
    {
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);
        var input = Valid();
        input.UsdToIrrRate = 600_000m;

        using (SignIn())
        {
            await Settings.UpdateAsync(input);
            var saved = await Settings.GetAsync();
            saved.UsdToIrrRate.ShouldBe(600_000m);
            saved.UsdToIrrRateUpdatedAt.ShouldNotBeNull();
        }

        Store.Get(SufiFinanceSettings.UsdToIrrRate).ShouldBe("600000");
        Store.Provider(SufiFinanceSettings.UsdToIrrRate).ShouldBe("G");
        Store.Get(SufiFinanceSettings.UsdToIrrRateUpdatedAt).ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task A_tenant_cannot_read_or_replace_the_host_usd_rate()
    {
        Store.Seed(SufiFinanceSettings.UsdToIrrRate, "600000");
        Store.Seed(SufiFinanceSettings.UsdToIrrRateUpdatedAt, "2026-11-03T00:00:00.0000000Z");
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);
        var tenantId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var input = Valid();
        input.UsdToIrrRate = 1m;

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        using (SignIn())
        {
            (await Settings.GetAsync()).UsdToIrrRate.ShouldBe(0m);
            (await Settings.GetAsync()).UsdToIrrRateUpdatedAt.ShouldBeNull();
            await Settings.UpdateAsync(input);
        }

        Store.Get(SufiFinanceSettings.UsdToIrrRate).ShouldBe("600000");
        Store.Get(SufiFinanceSettings.UsdToIrrRateUpdatedAt).ShouldBe("2026-11-03T00:00:00.0000000Z");
    }

    [Fact]
    public async Task Invoice_print_stays_off_until_an_administrator_saves_it()
    {
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);

        using (SignIn())
        {
            var before = await Settings.GetAsync();
            before.InvoicePrintEnabled.ShouldBeFalse();

            var input = Valid();
            input.InvoicePrintEnabled = true;
            await Settings.UpdateAsync(input);

            var after = await Settings.GetAsync();
            after.InvoicePrintEnabled.ShouldBeTrue();
        }

        Store.Get(SufiFinanceSettings.InvoicePrintEnabled).ShouldBe("true");
    }

    [Fact]
    public async Task A_negative_usd_rate_is_rejected()
    {
        Permissions.Grant(SufiFinancePermissions.Settings.Manage);
        var input = Valid();
        input.UsdToIrrRate = -1m;

        using (SignIn())
        {
            var exception = await Should.ThrowAsync<AbpValidationException>(() => Settings.UpdateAsync(input));
            exception.ValidationErrors.ShouldContain(error => error.MemberNames.Contains(nameof(FinanceSettingsDto.UsdToIrrRate)));
        }

        Store.Get(SufiFinanceSettings.UsdToIrrRate).ShouldBeNull();
    }

    private InvoiceVatSettingsReader Reader()
    {
        var definitions = Substitute.For<ISettingDefinitionManager>();
        definitions.GetAsync(SufiFinanceSettings.VatPercent)
            .Returns(new SettingDefinition(SufiFinanceSettings.VatPercent, "10"));
        return new InvoiceVatSettingsReader(Store, definitions, NullLogger<InvoiceVatSettingsReader>.Instance);
    }

    private IDisposable SignIn() =>
        GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString())], "Test")));

    private static FinanceSettingsDto Valid() => new()
    {
        VatEnabled = true,
        VatPercent = 10m,
        DefaultCurrencyCode = "IRR",
        DisplayCurrencyCode = "IRT",
        AiCreditNegativeGrace = 2m
    };

    private static Invoice Draft(decimal unitPrice)
    {
        var id = Guid.NewGuid();
        var invoice = new Invoice(id, null, "INV-TEST", CustomerId, "IRR", "Plan", null, null, "ext-1");
        invoice.ReplaceLines(
            [new InvoiceLineItem(Guid.NewGuid(), id, "Plan", 1, unitPrice, 0m, null, null, 0)],
            vatEnabled: true,
            vatPercent: 10m);
        return invoice;
    }
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(SufiFinanceApplicationContractsModule),
    typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationModule))]
[AdditionalAssembly(typeof(FinanceSettingsAppService))]
public class FinanceSettingsTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var store = new MemorySettings();
        context.Services.AddSingleton(store);
        context.Services.AddSingleton<ISettingProvider>(store);
        context.Services.AddSingleton<ISettingManager>(store);

        context.Services.AddSingleton<GrantChecker>();
        context.Services.Replace(ServiceDescriptor.Singleton<IPermissionChecker>(sp => sp.GetRequiredService<GrantChecker>()));
    }
}

public sealed class GrantChecker : IPermissionChecker
{
    private readonly ICurrentPrincipalAccessor _principalAccessor;
    private readonly HashSet<string> _granted = new(StringComparer.Ordinal);

    public GrantChecker(ICurrentPrincipalAccessor principalAccessor)
    {
        _principalAccessor = principalAccessor;
    }

    public void Clear() => _granted.Clear();

    public void Grant(params string[] names) => _granted.UnionWith(names);

    public Task<bool> IsGrantedAsync(string name) => Task.FromResult(IsGranted(name, _principalAccessor.Principal));

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string name) =>
        Task.FromResult(IsGranted(name, claimsPrincipal));

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names) =>
        IsGrantedAsync(_principalAccessor.Principal, names);

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string[] names)
    {
        var result = new MultiplePermissionGrantResult();
        foreach (var name in names)
        {
            result.Result[name] = IsGranted(name, claimsPrincipal)
                ? PermissionGrantResult.Granted
                : PermissionGrantResult.Prohibited;
        }

        return Task.FromResult(result);
    }

    private bool IsGranted(string name, ClaimsPrincipal? principal) =>
        principal?.Identities.Any(identity => identity.IsAuthenticated) == true && _granted.Contains(name);
}

public sealed class MemorySettings : ISettingProvider, ISettingManager
{
    private readonly Dictionary<string, string?> _values = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _providers = new(StringComparer.Ordinal);

    public void Seed(string name, string? value) => _values[name] = value;

    public void Clear()
    {
        _values.Clear();
        _providers.Clear();
    }

    public string? Get(string name) => _values.TryGetValue(name, out var value) ? value : null;

    public string? Provider(string name) => _providers.TryGetValue(name, out var provider) ? provider : null;

    public Task<string?> GetOrNullAsync(string name) => Task.FromResult(Get(name));

    public Task<List<SettingValue>> GetAllAsync(string[] names) =>
        Task.FromResult(names.Select(name => new SettingValue(name, Get(name) ?? string.Empty)).ToList());

    public Task<List<SettingValue>> GetAllAsync() =>
        Task.FromResult(_values.Select(pair => new SettingValue(pair.Key, pair.Value ?? string.Empty)).ToList());

    public Task<string?> GetOrNullAsync(string name, Guid? tenantId = null, bool fallback = true) => GetOrNullAsync(name);

    public Task SetAsync(string name, string? value, Guid? tenantId = null) =>
        SetForTenantOrGlobalAsync(tenantId, name, value);

    public Task<string?> GetOrNullGlobalAsync(string name) => GetOrNullAsync(name);

    public Task<string?> GetOrNullForTenantAsync(string name, Guid tenantId, bool fallback = true) => GetOrNullAsync(name);

    public Task<string?> GetOrNullForCurrentTenantAsync(string name, bool fallback = true) => GetOrNullAsync(name);

    public Task<string?> GetOrNullForUserAsync(Guid userId, string name, bool fallback = true) => GetOrNullAsync(name);

    public Task SetGlobalAsync(string name, string? value)
    {
        _values[name] = value;
        _providers[name] = "G";
        return Task.CompletedTask;
    }

    public Task SetForTenantAsync(Guid tenantId, string name, string? value)
    {
        if (name is SufiFinanceSettings.AiCreditNegativeGrace
            or SufiFinanceSettings.UsdToIrrRate
            or SufiFinanceSettings.UsdToIrrRateUpdatedAt)
        {
            throw new AbpException($"Setting '{name}' cannot be stored with the tenant provider.");
        }

        _values[name] = value;
        _providers[name] = "T";
        return Task.CompletedTask;
    }

    public Task SetForUserAsync(Guid userId, string name, string? value) => SetAsync(name, value);

    public Task SetForCurrentTenantAsync(string name, string? value) => SetAsync(name, value);

    public Task SetForTenantOrGlobalAsync(Guid? tenantId, string name, string? value) =>
        tenantId.HasValue ? SetForTenantAsync(tenantId.Value, name, value) : SetGlobalAsync(name, value);
}
