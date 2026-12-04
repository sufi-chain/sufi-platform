using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Distributed;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Captcha;
using Volo.Abp.Caching;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.Account.Application.Tests;

public class SimpleMathCaptchaProviderTests
{
    [Fact]
    public async Task Question_Uses_Ascii_Digits_Under_FaIr_And_Persian_Answer_Validates()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            var farsi = CultureInfo.GetCultureInfo("fa-IR");
            CultureInfo.CurrentCulture = farsi;
            CultureInfo.CurrentUICulture = farsi;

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

            var provider = new SimpleMathCaptchaProvider(cache, settings);
            var challenge = await provider.GenerateChallengeAsync();

            challenge.Question.ShouldNotBeNullOrWhiteSpace();
            Regex.IsMatch(challenge.Question, "^[0-9]+ \\+ [0-9]+ = \\?$").ShouldBeTrue(challenge.Question);

            var parts = challenge.Question.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var sum = int.Parse(parts[0], CultureInfo.InvariantCulture) + int.Parse(parts[2], CultureInfo.InvariantCulture);
            var persianAnswer = CaptchaDigits.ToPersian(sum.ToString(CultureInfo.InvariantCulture));
            persianAnswer.ShouldNotBe(sum.ToString(CultureInfo.InvariantCulture));

            var result = await provider.ValidateAsync(new CaptchaValidationContext
            {
                ChallengeId = challenge.ChallengeId,
                Answer = persianAnswer
            });

            result.IsValid.ShouldBeTrue();
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }
}
