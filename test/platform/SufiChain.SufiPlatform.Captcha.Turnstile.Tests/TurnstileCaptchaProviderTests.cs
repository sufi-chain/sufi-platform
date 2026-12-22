using System.Net;
using System.Text;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Captcha;
using SufiChain.SufiPlatform.Captcha.Turnstile;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Settings;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.Captcha.Turnstile.Tests;

public class TurnstileCaptchaProviderTests
{
    [Fact]
    public async Task Success_accepts_a_verified_token()
    {
        var provider = CreateProvider("""{"success":true}""");

        var result = await provider.ValidateAsync(new CaptchaValidationContext { Token = "token" });

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task Missing_token_fails_closed()
    {
        var provider = CreateProvider("""{"success":true}""");

        var result = await provider.ValidateAsync(new CaptchaValidationContext());

        result.IsValid.ShouldBeFalse();
        result.ErrorCode.ShouldBe(IdentitySecurityErrorCodes.CaptchaValidationFailed);
    }

    [Fact]
    public async Task Invalid_json_fails_closed()
    {
        var provider = CreateProvider("not-json");

        var result = await provider.ValidateAsync(new CaptchaValidationContext { Token = "token" });

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Turnstile_module_depends_on_captcha_and_settings()
    {
        var dependsOn = typeof(SufiCaptchaTurnstileModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), inherit: false)
            .Cast<DependsOnAttribute>()
            .SelectMany(attribute => attribute.DependedTypes);

        dependsOn.ShouldContain(typeof(SufiCaptchaModule));
        dependsOn.ShouldContain(typeof(AbpSettingsModule));
    }

    private static TurnstileCaptchaProvider CreateProvider(string responseBody)
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(IdentitySettingNames.Captcha.Turnstile.SecretKey).Returns("secret");

        var handler = new StubHandler(responseBody);
        var client = new HttpClient(handler);
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(TurnstileCaptchaProvider.HttpClientName).Returns(client);
        return new TurnstileCaptchaProvider(factory, settings);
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
