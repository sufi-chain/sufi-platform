using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Captcha.Recaptcha;

/// <summary>
/// Google reCAPTCHA provider using the siteverify API for v2 checkbox and v3 score tokens.
/// </summary>
public class RecaptchaCaptchaProvider : ICaptchaProvider, ITransientDependency
{
    public const string HttpClientName = "Sufi.Captcha.Recaptcha";

    private const string SiteVerifyUrl = "https://www.google.com/recaptcha/api/siteverify";
    private const double DefaultMinScore = 0.5;

    protected IHttpClientFactory HttpClientFactory { get; }

    protected ISettingProvider SettingProvider { get; }

    public string Name => CaptchaProviderNames.Recaptcha;

    public RecaptchaCaptchaProvider(
        IHttpClientFactory httpClientFactory,
        ISettingProvider settingProvider)
    {
        HttpClientFactory = httpClientFactory;
        SettingProvider = settingProvider;
    }

    public virtual async Task<CaptchaChallenge> GenerateChallengeAsync(CancellationToken cancellationToken = default)
    {
        var siteKey = await SettingProvider.GetOrNullAsync(IdentitySettingNames.Captcha.Recaptcha.SiteKey);

        return new CaptchaChallenge
        {
            ProviderName = Name,
            SiteKey = siteKey
        };
    }

    public virtual async Task<CaptchaValidationResult> ValidateAsync(
        CaptchaValidationContext context,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(context.Token))
        {
            return CaptchaValidationResult.Failure(IdentitySecurityErrorCodes.CaptchaValidationFailed);
        }

        var secretKey = await SettingProvider.GetOrNullAsync(IdentitySettingNames.Captcha.Recaptcha.SecretKey);
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            return CaptchaValidationResult.Failure(IdentitySecurityErrorCodes.CaptchaValidationFailed);
        }

        var version = await SettingProvider.GetOrNullAsync(IdentitySettingNames.Captcha.Recaptcha.Version);
        var isV3 = string.Equals(version, "v3", StringComparison.OrdinalIgnoreCase);
        var isV2 = string.IsNullOrWhiteSpace(version) ||
                   string.Equals(version, "v2checkbox", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(version, "v2", StringComparison.OrdinalIgnoreCase);
        if (!isV3 && !isV2)
        {
            return CaptchaValidationResult.Failure(IdentitySecurityErrorCodes.CaptchaValidationFailed);
        }

        try
        {
            using var requestContent = new FormUrlEncodedContent(BuildVerifyForm(context, secretKey));
            var httpClient = HttpClientFactory.CreateClient(HttpClientName);
            using var response = await httpClient.PostAsync(SiteVerifyUrl, requestContent, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return CaptchaValidationResult.Failure(IdentitySecurityErrorCodes.CaptchaValidationFailed);
            }

            var payload = await response.Content.ReadFromJsonAsync<RecaptchaSiteVerifyResponse>(cancellationToken: cancellationToken);
            if (payload?.Success != true)
            {
                return CaptchaValidationResult.Failure(IdentitySecurityErrorCodes.CaptchaValidationFailed);
            }

            if (isV3)
            {
                var minScore = await GetMinScoreAsync();
                if (payload.Score is null || payload.Score < minScore)
                {
                    return CaptchaValidationResult.Failure(IdentitySecurityErrorCodes.CaptchaValidationFailed);
                }
            }

            return CaptchaValidationResult.Success();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
        {
            return CaptchaValidationResult.Failure(IdentitySecurityErrorCodes.CaptchaValidationFailed);
        }
    }

    private async Task<double> GetMinScoreAsync()
    {
        var value = await SettingProvider.GetOrNullAsync(IdentitySettingNames.Captcha.Recaptcha.MinScore);
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) &&
            parsed is >= 0 and <= 1)
        {
            return parsed;
        }

        return DefaultMinScore;
    }

    private static Dictionary<string, string> BuildVerifyForm(CaptchaValidationContext context, string secretKey)
    {
        var form = new Dictionary<string, string>
        {
            ["secret"] = secretKey,
            ["response"] = context.Token!
        };

        if (!string.IsNullOrWhiteSpace(context.RemoteIp))
        {
            form["remoteip"] = context.RemoteIp;
        }

        return form;
    }

    private sealed class RecaptchaSiteVerifyResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("score")]
        public double? Score { get; set; }
    }
}
