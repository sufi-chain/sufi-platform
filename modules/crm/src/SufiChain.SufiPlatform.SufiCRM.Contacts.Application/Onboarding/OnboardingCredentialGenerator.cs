using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Identity.Integration;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

/// <summary>
/// Generates onboarding passwords that satisfy Identity password policy
/// via <see cref="IIdentitySettingsIntegrationService"/>.
/// </summary>
public class OnboardingCredentialGenerator : IOnboardingCredentialGenerator, ITransientDependency
{
    protected IIdentitySettingsIntegrationService IdentitySettings { get; }

    private const string Lower = "abcdefghijkmnopqrstuvwxyz";
    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Digits = "23456789";
    private const string Special = "!@#$%^&*()-_=+";

    public OnboardingCredentialGenerator(IIdentitySettingsIntegrationService identitySettings)
    {
        IdentitySettings = identitySettings;
    }

    public virtual async Task<string> GeneratePasswordAsync()
    {
        var requirements = await IdentitySettings.GetPasswordRequirementsAsync();
        var length = requirements.RequiredLength;
        if (length < 8)
        {
            length = 8;
        }

        var pool = new StringBuilder();
        var required = new List<char>();

        if (requirements.RequireLowercase) { pool.Append(Lower); required.Add(Pick(Lower)); }
        if (requirements.RequireUppercase) { pool.Append(Upper); required.Add(Pick(Upper)); }
        if (requirements.RequireDigit) { pool.Append(Digits); required.Add(Pick(Digits)); }
        if (requirements.RequireNonAlphanumeric) { pool.Append(Special); required.Add(Pick(Special)); }
        if (pool.Length == 0) { pool.Append(Lower).Append(Upper).Append(Digits); }

        var chars = new List<char>(required);
        while (chars.Count < length)
        {
            chars.Add(Pick(pool.ToString()));
        }

        Shuffle(chars);
        return new string(chars.ToArray());
    }

    private static char Pick(string source)
    {
        return source[RandomNumberGenerator.GetInt32(source.Length)];
    }

    private static void Shuffle(List<char> list)
    {
        var n = list.Count;
        while (n > 1)
        {
            n--;
            var k = RandomNumberGenerator.GetInt32(n + 1);
            (list[k], list[n]) = (list[n], list[k]);
        }
    }
}
