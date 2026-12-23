using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Providers.Sms.Kavenegar;
using SufiChain.SufiPlatform.SufiCom.Providers.Voice.Kavenegar;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Providers.Otp;

public class KavenegarVoiceOtpTests
{
    [Fact]
    public void Configure_Should_Reject_A_Missing_Api_Key()
    {
        var channel = new KavenegarVoiceChannel(NullLogger<KavenegarVoiceChannel>.Instance);
        var error = Should.Throw<AbpException>(() => channel.Configure(new Dictionary<string, string>()));
        error.Message.ShouldContain("ApiKey");
    }

    [Fact]
    public void Voice_Channel_Should_Report_A_Missing_Otp_Template()
    {
        var channel = NewVoiceChannel(new FakeLookupClient(), withTemplate: false);

        channel.GetOtpConfigurationError().ShouldBe(OtpProviderSettingKeys.TemplateRequiredError);
    }

    [Fact]
    public async Task Voice_Channel_Should_Not_Call_The_Gateway_Without_A_Template()
    {
        var lookup = new FakeLookupClient();
        var channel = NewVoiceChannel(lookup, withTemplate: false);

        var result = await channel.SendOtpAsync(NewOtp());

        result.Success.ShouldBeFalse();
        result.ErrorMessage.ShouldBe(OtpProviderSettingKeys.TemplateRequiredError);
        lookup.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Voice_Channel_Should_Use_The_Call_Lookup_And_Local_Number()
    {
        var lookup = new FakeLookupClient();
        var channel = NewVoiceChannel(lookup, withTemplate: true);

        var result = await channel.SendOtpAsync(NewOtp());

        result.Success.ShouldBeTrue();
        result.ExternalId.ShouldBe("42");
        var call = lookup.Calls.ShouldHaveSingleItem();
        call.Receptor.ShouldBe("09121234567");
        call.Token.ShouldBe("123456");
        call.Template.ShouldBe("login-verify");
        call.Type.ShouldBe(KavenegarVerifyLookupClient.TypeCall);
    }

    [Theory]
    [InlineData("09121234567")]
    [InlineData("+989121234567")]
    [InlineData("۰۹۱۲۱۲۳۴۵۶۷")]
    public async Task Voice_Channel_Should_Post_The_Local_Number_On_The_Call_Lookup(string phone)
    {
        var handler = new RecordingHttpMessageHandler(
            """{"return":{"status":200,"message":"تایید شد"},"entries":[{"messageid":8792343,"status":5}]}""");
        var logger = new CapturingLogger<KavenegarVoiceChannel>();
        var channel = NewHttpChannel(handler, logger, "super-secret-key");

        var result = await channel.SendOtpAsync(NewOtp(phone, "654321"));

        result.Success.ShouldBeTrue();
        result.ExternalId.ShouldBe("8792343");
        var (request, body) = handler.Requests.ShouldHaveSingleItem();
        request.RequestUri!.ToString().ShouldContain("/verify/lookup.json");
        request.RequestUri.ToString().ShouldContain("super-secret-key");
        FormValue(body, "receptor").ShouldBe("09121234567");
        FormValue(body, "token").ShouldBe("654321");
        FormValue(body, "type").ShouldBe(KavenegarVerifyLookupClient.TypeCall);
        logger.Lines.ShouldAllBe(line => !line.Contains("super-secret-key") && !line.Contains("654321"));
    }

    [Fact]
    public async Task Voice_Channel_Should_Report_A_Provider_Status_As_A_Localization_Key()
    {
        var handler = new RecordingHttpMessageHandler(
            """{"return":{"status":418,"message":"اعتبار کافی نیست"},"entries":null}""");
        var channel = NewHttpChannel(handler, new CapturingLogger<KavenegarVoiceChannel>(), "super-secret-key");

        var result = await channel.SendOtpAsync(NewOtp());

        result.Success.ShouldBeFalse();
        result.IsTransientFailure.ShouldBeFalse();
        result.StatusCode.ShouldBe(418);
        result.ErrorMessage.ShouldBe(OtpFailureMessages.Format(OtpFailureMessages.KavenegarRejected, 418));
    }

    [Fact]
    public async Task Voice_Channel_Should_Report_A_Timeout_Without_Logging_The_Api_Key_Or_Code()
    {
        var handler = new RecordingHttpMessageHandler("{}") { WaitUntilCancelled = true };
        var logger = new CapturingLogger<KavenegarVoiceChannel>();
        var channel = NewHttpChannel(handler, logger, "super-secret-key", timeoutSeconds: "1");

        var result = await channel.SendOtpAsync(NewOtp("+989121234567", "654321"));

        result.Success.ShouldBeFalse();
        result.IsTransientFailure.ShouldBeTrue();
        result.ErrorMessage.ShouldBe(OtpFailureMessages.TimedOut);
        logger.Lines.ShouldAllBe(line => !line.Contains("super-secret-key") && !line.Contains("654321"));
    }

    [Fact]
    public async Task GetDeliveryStatus_Should_Reject_A_Non_Numeric_External_Id()
    {
        var channel = new KavenegarVoiceChannel(NullLogger<KavenegarVoiceChannel>.Instance);
        channel.Configure(new Dictionary<string, string> { ["ApiKey"] = "test-key" });

        await Should.ThrowAsync<ArgumentException>(() => channel.GetDeliveryStatusAsync("not-a-number"));
    }

    [Fact]
    public async Task HealthCheck_Should_Fail_Closed_When_The_Provider_Is_Not_Configured()
    {
        var channel = new KavenegarVoiceChannel(NullLogger<KavenegarVoiceChannel>.Instance);

        var result = await channel.HealthCheckAsync();

        result.IsHealthy.ShouldBeFalse();
        result.Message.ShouldBe("Communication:ProviderNotConfigured");
    }

    private static KavenegarVoiceChannel NewHttpChannel(
        RecordingHttpMessageHandler handler,
        CapturingLogger<KavenegarVoiceChannel> logger,
        string apiKey,
        string? timeoutSeconds = null)
    {
        var settings = new Dictionary<string, string>
        {
            ["ApiKey"] = apiKey,
            [OtpProviderSettingKeys.Template] = "verify",
            [OtpProviderSettingKeys.TemplateLogin] = "login-verify"
        };
        if (timeoutSeconds != null)
        {
            settings["TimeoutSeconds"] = timeoutSeconds;
        }

        var channel = new KavenegarVoiceChannel(logger, new KavenegarVerifyLookupClient(new HttpClient(handler)));
        channel.Configure(settings);
        return channel;
    }

    private static string FormValue(string body, string key)
    {
        foreach (var pair in body.Split('&'))
        {
            var separator = pair.IndexOf('=');
            if (separator < 0)
            {
                continue;
            }

            var name = Uri.UnescapeDataString(pair.Substring(0, separator).Replace("+", " "));
            if (name == key)
            {
                return Uri.UnescapeDataString(pair.Substring(separator + 1).Replace("+", " "));
            }
        }

        throw new InvalidOperationException("Missing form field " + key);
    }

    private static KavenegarVoiceChannel NewVoiceChannel(FakeLookupClient lookup, bool withTemplate)
    {
        var channel = new KavenegarVoiceChannel(NullLogger<KavenegarVoiceChannel>.Instance, lookup);
        var settings = new Dictionary<string, string> { ["ApiKey"] = "test-key" };
        if (withTemplate)
        {
            settings[OtpProviderSettingKeys.Template] = "verify";
            settings[OtpProviderSettingKeys.TemplateLogin] = "login-verify";
        }

        channel.Configure(settings);
        return channel;
    }

    private static OtpMessage NewOtp(string phone = "+989121234567", string code = "123456") => new()
    {
        Phone = phone,
        Code = code,
        Purpose = OtpPurposes.Login,
        Content = "Your code is " + code,
        IdempotencyKey = "Login:" + phone + ":1"
    };

    private sealed class FakeLookupClient : KavenegarVerifyLookupClient
    {
        public FakeLookupClient()
            : base(new HttpClient(new RecordingHttpMessageHandler("{}", HttpStatusCode.InternalServerError)))
        {
        }

        public List<(string Receptor, string Token, string Template, string Type)> Calls { get; } = new();

        public override Task<KavenegarLookupResult> LookupAsync(
            string apiKey,
            string receptor,
            string token,
            string template,
            string type,
            TimeSpan timeout,
            CancellationToken cancellationToken = default)
        {
            Calls.Add((receptor, token, template, type));
            return Task.FromResult(new KavenegarLookupResult { ReturnStatus = 200, MessageId = 42 });
        }
    }
}
