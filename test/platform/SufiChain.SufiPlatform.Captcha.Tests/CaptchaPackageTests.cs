using System.Globalization;
using Microsoft.Extensions.Caching.Distributed;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Captcha;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Settings;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.Captcha.Tests;

public class CaptchaPackageTests
{
    [Theory]
    [InlineData("۱۲", "12")]
    [InlineData("١٢", "12")]
    [InlineData("12", "12")]
    [InlineData(null, "")]
    public void Digits_normalize_persian_and_arabic_indic_numerals(string? input, string expected)
    {
        CaptchaDigits.Normalize(input).ShouldBe(expected);
    }

    [Fact]
    public void Digits_render_latin_numbers_as_persian()
    {
        CaptchaDigits.ToPersian("2 + 3 = ?").ShouldBe("۲ + ۳ = ?");
    }

    [Fact]
    public void Registry_finds_providers_without_regard_to_case()
    {
        var registry = new CaptchaProviderRegistry([new NullCaptchaProvider(), CreateSimpleProvider()]);

        registry.GetRequiredProvider("simple").Name.ShouldBe(CaptchaProviderNames.Simple);
        registry.FindProvider("missing").ShouldBeNull();
        Should.Throw<BusinessException>(() => registry.GetRequiredProvider("missing"))
            .Code.ShouldBe(CaptchaErrorCodes.ProviderNotFound);
    }

    [Fact]
    public async Task Resolver_falls_back_to_simple_when_the_configured_provider_is_missing()
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(IdentitySettingNames.Captcha.Provider).Returns("Turnstile");
        var registry = new CaptchaProviderRegistry([CreateSimpleProvider(), new NullCaptchaProvider()]);
        var resolver = new CaptchaProviderResolver(settings, registry);

        var provider = await resolver.ResolveAsync();

        provider.Name.ShouldBe(CaptchaProviderNames.Simple);
    }

    [Fact]
    public async Task Validator_requires_register_captcha_when_the_setting_is_missing()
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(IdentitySettingNames.Captcha.IsEnabled).Returns((string?)null);
        settings.GetOrNullAsync(IdentitySettingNames.Captcha.RequiredOnRegister).Returns((string?)null);
        var provider = Substitute.For<ICaptchaProvider>();
        provider.ValidateAsync(Arg.Any<CaptchaValidationContext>(), Arg.Any<CancellationToken>())
            .Returns(CaptchaValidationResult.Failure(IdentitySecurityErrorCodes.CaptchaValidationFailed));
        var resolver = Substitute.For<ICaptchaProviderResolver>();
        resolver.ResolveAsync(Arg.Any<CancellationToken>()).Returns(provider);
        var validator = new CaptchaValidator(settings, resolver);

        var result = await validator.ValidateAsync(new CaptchaValidationContext
        {
            Purpose = CaptchaPurpose.Register
        });

        result.IsValid.ShouldBeFalse();
        await provider.Received(1).ValidateAsync(Arg.Any<CaptchaValidationContext>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Simple_math_challenge_accepts_persian_digits_and_rejects_replay()
    {
        var (provider, _) = CreateSimpleProviderWithCache();
        var challenge = await provider.GenerateChallengeAsync();
        var answer = Solve(challenge.Question!);

        var first = await provider.ValidateAsync(new CaptchaValidationContext
        {
            ChallengeId = challenge.ChallengeId,
            Answer = CaptchaDigits.ToPersian(answer)
        });
        var replay = await provider.ValidateAsync(new CaptchaValidationContext
        {
            ChallengeId = challenge.ChallengeId,
            Answer = answer
        });

        first.IsValid.ShouldBeTrue();
        replay.IsValid.ShouldBeFalse();
        replay.ErrorCode.ShouldBe(IdentitySecurityErrorCodes.CaptchaValidationFailed);
    }

    [Fact]
    public async Task Simple_math_challenge_is_consumed_after_a_wrong_answer()
    {
        var (provider, _) = CreateSimpleProviderWithCache();
        var challenge = await provider.GenerateChallengeAsync();
        var answer = Solve(challenge.Question!);

        var wrong = await provider.ValidateAsync(new CaptchaValidationContext
        {
            ChallengeId = challenge.ChallengeId,
            Answer = "0"
        });
        var retry = await provider.ValidateAsync(new CaptchaValidationContext
        {
            ChallengeId = challenge.ChallengeId,
            Answer = answer
        });

        wrong.IsValid.ShouldBeFalse();
        retry.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Captcha_module_depends_on_settings_and_caching()
    {
        var dependsOn = typeof(SufiCaptchaModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), inherit: false)
            .Cast<DependsOnAttribute>()
            .SelectMany(attribute => attribute.DependedTypes);

        dependsOn.ShouldContain(typeof(AbpSettingsModule));
        dependsOn.ShouldContain(typeof(AbpCachingModule));
    }

    private static SimpleMathCaptchaProvider CreateSimpleProvider()
    {
        return CreateSimpleProviderWithCache().Provider;
    }

    private static (SimpleMathCaptchaProvider Provider, Dictionary<string, SimpleMathCaptchaCacheItem> Items) CreateSimpleProviderWithCache()
    {
        var items = new Dictionary<string, SimpleMathCaptchaCacheItem>(StringComparer.Ordinal);
        var cache = Substitute.For<IDistributedCache<SimpleMathCaptchaCacheItem>>();
        cache.SetAsync(
                Arg.Any<string>(),
                Arg.Any<SimpleMathCaptchaCacheItem>(),
                Arg.Any<DistributedCacheEntryOptions?>(),
                Arg.Any<bool?>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                items[call.ArgAt<string>(0)] = call.ArgAt<SimpleMathCaptchaCacheItem>(1);
                return Task.CompletedTask;
            });
        cache.GetAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => items.GetValueOrDefault(call.ArgAt<string>(0)));
        cache.RemoveAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                items.Remove(call.ArgAt<string>(0));
                return Task.CompletedTask;
            });

        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(Arg.Any<string>()).Returns((string?)null);
        return (new SimpleMathCaptchaProvider(cache, settings), items);
    }

    private static string Solve(string question)
    {
        var parts = question.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var sum = int.Parse(parts[0], CultureInfo.InvariantCulture) + int.Parse(parts[2], CultureInfo.InvariantCulture);
        return sum.ToString(CultureInfo.InvariantCulture);
    }
}
