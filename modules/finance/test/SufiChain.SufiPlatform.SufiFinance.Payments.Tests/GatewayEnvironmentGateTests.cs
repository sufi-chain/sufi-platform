using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;
using SufiChain.SufiPlatform.SufiFinance.Payments.Virtual;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// FIN-41: saving a gateway with Active on uses the same environment gate as Activate.
/// An inactive save stays allowed. Sandbox-only providers still cannot be saved for Production.
/// </summary>
public class GatewayEnvironmentGateTests : AbpIntegratedTest<GatewayEnvironmentGateTestModule>
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    public GatewayEnvironmentGateTests()
    {
        GetRequiredService<TestPermissionChecker>().Grant(
            SufiFinancePaymentsPermissions.ManageGateways,
            SufiFinancePaymentsPermissions.Default);
    }

    [Fact]
    public async Task Create_ProductionInactive_NonSandboxProvider_Saves()
    {
        using (AsHost())
        {
            var created = await GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(
                ZarinPal(GatewayEnvironment.Production, isActive: false));
            created.IsActive.ShouldBeFalse();
            created.Environment.ShouldBe(GatewayEnvironment.Production);
        }
    }

    [Fact]
    public async Task Create_ProductionActive_EnvironmentBlocked_Throws()
    {
        using (AsHost())
        {
            var exception = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(
                    ZarinPal(GatewayEnvironment.Production, isActive: true)));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed);
            exception.Data["ProviderKey"].ShouldBe(ShaparakZarinPalPaymentProvider.ProviderKey);
            exception.Data["Environment"].ShouldBe(GatewayEnvironment.Production);
        }
    }

    [Fact]
    public async Task Update_SetActiveInBlockedEnvironment_Throws()
    {
        using (AsHost())
        {
            var admin = GetRequiredService<IAdminGatewayConfigAppService>();
            var created = await admin.CreateAsync(ZarinPal(GatewayEnvironment.Production, isActive: false));
            var update = ZarinPal(GatewayEnvironment.Production, isActive: true);
            var exception = await Should.ThrowAsync<BusinessException>(() => admin.UpdateAsync(created.Id, update));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed);
            (await admin.GetAsync(created.Id)).IsActive.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task SetActive_BlockedEnvironment_Throws_GatewayEnvironmentNotAllowed()
    {
        using (AsHost())
        {
            var admin = GetRequiredService<IAdminGatewayConfigAppService>();
            var created = await admin.CreateAsync(ZarinPal(GatewayEnvironment.Production, isActive: false));
            var exception = await Should.ThrowAsync<BusinessException>(() => admin.SetActiveAsync(created.Id, true));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed);
        }
    }

    [Fact]
    public async Task Charge_BlockedEnvironment_StillThrows()
    {
        using (AsHost())
        {
            var created = await GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(
                ZarinPal(GatewayEnvironment.Production, isActive: false));
            var stored = await GetRequiredService<IGatewayConfigRepository>().GetAsync(created.Id);
            stored.Activate();
            await GetRequiredService<IGatewayConfigRepository>().UpdateAsync(stored, autoSave: true);
            var exception = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<IPaymentAppService>().CreateAsync(new CreatePaymentDto
                {
                    Amount = 10_000m,
                    CurrencyCode = "IRR",
                    GatewayConfigId = created.Id,
                    IdempotencyKey = "prod-blocked",
                    PayerRedirectUri = "/panel/portal/finance/payment/result"
                }));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed);
        }
    }

    [Fact]
    public async Task SandboxOnlyProvider_ProductionSave_Throws()
    {
        using (AsHost())
        {
            var exception = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(new SaveGatewayConfigDto
                {
                    Name = "Virtual production",
                    ProviderKey = VirtualPaymentProvider.ProviderKey,
                    IsActive = false,
                    TimeoutMinutes = 20,
                    Environment = GatewayEnvironment.Production,
                    SupportedCurrencyCodes = ["IRR"]
                }));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed);
            exception.Data["ProviderKey"].ShouldBe(VirtualPaymentProvider.ProviderKey);
        }
    }

    private static SaveGatewayConfigDto ZarinPal(GatewayEnvironment environment, bool isActive) => new()
    {
        Name = "ZarinPal",
        ProviderKey = ShaparakZarinPalPaymentProvider.ProviderKey,
        IsActive = isActive,
        TimeoutMinutes = 20,
        Environment = environment,
        SupportedCurrencyCodes = ["IRR"],
        Parameters = new Dictionary<string, string?>
        {
            [ShaparakZarinPalPaymentProvider.MerchantIdParameter] = ZarinPalSandboxScript.FakeMerchantId
        }
    };

    private IDisposable AsHost() =>
        GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AbpClaimTypes.UserId, UserId.ToString())],
            authenticationType: "Test")));
}

[DependsOn(typeof(ZarinPalSandboxTestModule), typeof(SufiFinanceVirtualProviderModule))]
public class GatewayEnvironmentGateTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SufiFinance:Payments:EnabledProviders:0"] = ShaparakZarinPalPaymentProvider.ProviderKey,
                ["SufiFinance:Payments:EnabledProviders:1"] = VirtualPaymentProvider.ProviderKey,
                ["SufiFinance:Payments:AllowedEnvironments:0"] = nameof(GatewayEnvironment.Sandbox),
                ["SufiFinance:Payments:PublicCallbackBaseUrl"] = "https://console.example",
                ["App:SelfUrl"] = "https://console.example"
            })
            .Build();
        context.Services.Replace(ServiceDescriptor.Singleton<IConfiguration>(configuration));
    }
}
