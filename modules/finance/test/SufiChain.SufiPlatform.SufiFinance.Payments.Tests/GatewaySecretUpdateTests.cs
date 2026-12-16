using System.Security.Claims;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;
using Volo.Abp;
using Volo.Abp.Security.Claims;
using Volo.Abp.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// FIN-02 through the gateway app service: explicit clear removes an optional secret,
/// and a missing required parameter names the field.
/// </summary>
public class GatewaySecretUpdateTests : AbpIntegratedTest<ZarinPalSandboxTestModule>
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    public GatewaySecretUpdateTests()
    {
        GetRequiredService<TestPermissionChecker>().Grant(SufiFinancePaymentsPermissions.ManageGateways);
    }

    [Fact]
    public async Task Update_ExplicitClearOptionalSecret_Removes()
    {
        Guid id;
        using (AsHost())
        {
            var admin = GetRequiredService<IAdminGatewayConfigAppService>();
            var created = await admin.CreateAsync(Gateway(includeToken: true));
            id = created.Id;
            created.Parameters["AuthorizationToken"].ShouldBe(GatewayMapping.MaskedSecret);

            var kept = await admin.UpdateAsync(id, Gateway(includeToken: false));
            kept.Parameters["AuthorizationToken"].ShouldBe(GatewayMapping.MaskedSecret);

            var cleared = await admin.UpdateAsync(id, Gateway(
                includeToken: false,
                cleared: [ShaparakZarinPalPaymentProvider.AuthorizationTokenParameter]));
            cleared.Parameters.ContainsKey(ShaparakZarinPalPaymentProvider.AuthorizationTokenParameter).ShouldBeFalse();
            cleared.Parameters["MerchantId"].ShouldBe(ZarinPalSandboxScript.FakeMerchantId);
        }
    }

    [Fact]
    public async Task Update_BlankRequiredSecret_NoStored_ThrowsParameterRequired()
    {
        using (AsHost())
        {
            var input = Gateway(includeToken: false);
            input.Parameters[ShaparakZarinPalPaymentProvider.MerchantIdParameter] = "  ";
            var exception = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(input));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayParameterRequired);
            exception.Data["ParameterName"].ShouldBe("Merchant ID");
        }
    }

    [Fact]
    public void Gateway_admin_localizes_parameter_errors()
    {
        var path = Find("modules/finance/src/SufiChain.SufiPlatform.SufiFinance.Payments.Application/Gateways/AdminGatewayConfigAppService.cs");
        File.ReadAllText(path).ShouldContain("LocalizationResource = typeof(SufiFinanceResource)");
    }

    private static string Find(string relative)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(relative);
    }

    private static SaveGatewayConfigDto Gateway(bool includeToken, IEnumerable<string>? cleared = null) => new()
    {
        Name = "Sandbox ZarinPal",
        ProviderKey = ShaparakZarinPalPaymentProvider.ProviderKey,
        IsActive = false,
        TimeoutMinutes = 20,
        Environment = GatewayEnvironment.Sandbox,
        SupportedCurrencyCodes = ["IRR"],
        ClearedParameterNames = cleared?.ToList() ?? [],
        Parameters = new Dictionary<string, string?>
        {
            [ShaparakZarinPalPaymentProvider.MerchantIdParameter] = ZarinPalSandboxScript.FakeMerchantId,
            [ShaparakZarinPalPaymentProvider.AuthorizationTokenParameter] = includeToken
                ? ZarinPalSandboxScript.FakeRefundToken
                : "   "
        }
    };

    private IDisposable AsHost()
    {
        var user = GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AbpClaimTypes.UserId, UserId.ToString())],
            authenticationType: "Test")));
        return user;
    }
}
