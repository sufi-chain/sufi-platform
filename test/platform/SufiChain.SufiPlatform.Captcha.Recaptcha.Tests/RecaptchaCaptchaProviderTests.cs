using System.Net;
using System.Text;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Captcha;
using SufiChain.SufiPlatform.Captcha.Recaptcha;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Settings;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.Captcha.Recaptcha.Tests;

public class RecaptchaCaptchaProviderTests
{
    [Fact]
    public async Task V2_success_accepts_a_verified_token()
    {
        var provider = CreateProvider("v2checkbox", """{"success":true}""");

        var result = await provider.ValidateAsync(new CaptchaValidationContext { Token = "token" });

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task V3_rejects_a_score_below_the_configured_minimum()
    {
        var provider = CreateProvider("v3", """{"success":true,"score":0.2}""", minScore: "0.5");

        var result = await provider.ValidateAsync(new CaptchaValidationContext { Token = "token" });

        result.IsValid.ShouldBeFalse();
        result.ErrorCode.ShouldBe(IdentitySecurityErrorCodes.CaptchaValidationFailed);
    }

    [Fact]
    public async Task V3_accepts_a_score_at_or_above_the_configured_minimum()
    {
        var provider = CreateProvider("v3", """{"success":true,"score":0.9}""", minScore: "0.5");

        var result = await provider.ValidateAsync(new CaptchaValidationContext { Token = "token" });

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task Unknown_version_fails_closed()
    {
        var provider = CreateProvider("v1", """{"success":true}""");

        var result = await provider.ValidateAsync(new CaptchaValidationContext { Token = "token" });

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task Invalid_json_fails_closed()
    {
        var provider = CreateProvider("v2checkbox", "not-json");

        var result = await provider.ValidateAsync(new CaptchaValidationContext { Token = "token" });

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Recaptcha_module_depends_on_captcha_and_settings()
    {
        var dependsOn = typeof(SufiCaptchaRecaptchaModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), inherit: false)
            .Cast<DependsOnAttribute>()
            .SelectMany(attribute => attribute.DependedTypes);

        dependsOn.ShouldContain(typeof(SufiCaptchaModule));
        dependsOn.ShouldContain(typeof(AbpSettingsModule));
    }

    private static RecaptchaCaptchaProvider CreateProvider(string version, string responseBody, string? minScore = "0.5")
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(IdentitySettingNames.Captcha.Recaptcha.SecretKey).Returns("secret");
        settings.GetOrNullAsync(IdentitySettingNames.Captcha.Recaptcha.Version).Returns(version);
        settings.GetOrNullAsync(IdentitySettingNames.Captcha.Recaptcha.MinScore).Returns(minScore);

        var handler = new StubHandler(responseBody);
        var client = new HttpClient(handler);
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(RecaptchaCaptchaProvider.HttpClientName).Returns(client);
        return new RecaptchaCaptchaProvider(factory, settings);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly string _responseBody;

        public StubHandler(string responseBody)
        {
            _responseBody = responseBody;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_responseBody, Encoding.UTF8, "application/json")
            });
        }
    }
}
