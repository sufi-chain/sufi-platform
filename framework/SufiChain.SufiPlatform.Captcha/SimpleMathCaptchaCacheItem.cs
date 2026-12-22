using Volo.Abp.Caching;

namespace SufiChain.SufiPlatform.Captcha;

/// <summary>
/// Cached answer hash for simple math captcha challenges.
/// </summary>
[CacheName("SufiCaptchaSimpleMath")]
public class SimpleMathCaptchaCacheItem
{
    public string AnswerHash { get; set; } = string.Empty;
}
