using SufiChain.SufiPlatform.Identity.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Captcha;

/// <summary>
/// Applies captcha enablement and per-purpose requirements before provider validation.
/// </summary>
public class CaptchaValidator : ICaptchaValidator, ITransientDependency
{
    protected ISettingProvider SettingProvider { get; }

    protected ICaptchaProviderResolver ProviderResolver { get; }

    public CaptchaValidator(
        ISettingProvider settingProvider,
        ICaptchaProviderResolver providerResolver)
    {
        SettingProvider = settingProvider;
        ProviderResolver = providerResolver;
    }

    public virtual async Task<CaptchaValidationResult> ValidateAsync(
        CaptchaValidationContext context,
        CancellationToken cancellationToken = default)
    {
        if (!await IsEnabledAsync())
        {
            return CaptchaValidationResult.Success();
        }

        if (!await IsRequiredForPurposeAsync(context.Purpose))
        {
            return CaptchaValidationResult.Success();
        }

        var provider = await ProviderResolver.ResolveAsync(cancellationToken);
        return await provider.ValidateAsync(context, cancellationToken);
    }

    protected virtual async Task<bool> IsEnabledAsync()
    {
        return ReadBool(
            await SettingProvider.GetOrNullAsync(IdentitySettingNames.Captcha.IsEnabled),
            defaultValue: true);
    }

    protected virtual async Task<bool> IsRequiredForPurposeAsync(CaptchaPurpose purpose)
    {
        var (settingName, defaultRequired) = purpose switch
        {
            CaptchaPurpose.Register => (IdentitySettingNames.Captcha.RequiredOnRegister, true),
            CaptchaPurpose.Login => (IdentitySettingNames.Captcha.RequiredOnLogin, false),
            CaptchaPurpose.ForgotPassword => (IdentitySettingNames.Captcha.RequiredOnForgotPassword, true),
            CaptchaPurpose.OtpSend => (IdentitySettingNames.Captcha.RequiredOnOtpSend, true),
            CaptchaPurpose.EmailConfirmationResend => (IdentitySettingNames.Captcha.RequiredOnEmailConfirmationResend, true),
            _ => throw new ArgumentOutOfRangeException(nameof(purpose), purpose, null)
        };

        return ReadBool(await SettingProvider.GetOrNullAsync(settingName), defaultRequired);
    }

    private static bool ReadBool(string? value, bool defaultValue)
    {
        return bool.TryParse(value, out var parsed) ? parsed : defaultValue;
    }
}
