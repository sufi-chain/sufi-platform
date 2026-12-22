using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Email;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCom.Smtp;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom;

public class SufiComReviewTests
{
    [Theory]
    [InlineData("+989121234567", "9121234567")]
    [InlineData("00989121234567", "9121234567")]
    [InlineData("09121234567", "9121234567")]
    [InlineData("۰۹۱۲۱۲۳۴۵۶۷", "9121234567")]
    public void Iranian_mobile_normalizes_common_prefixes(string input, string expected)
    {
        IranianMobileNumber.ToNationalNumber(input).ShouldBe(expected);
        IranianMobileNumber.ToLocal(input).ShouldBe("0" + expected);
        IranianMobileNumber.ToInternational(input).ShouldBe("+98" + expected);
    }

    [Fact]
    public void Iranian_mobile_rejects_non_mobile_numbers()
    {
        IranianMobileNumber.ToNationalNumber("02112345678").ShouldBeNull();
        IranianMobileNumber.ToLocal("not-a-phone").ShouldBe("not-a-phone");
    }

    [Fact]
    public void Otp_template_prefers_purpose_then_default()
    {
        var settings = new Dictionary<string, string>
        {
            [OtpProviderSettingKeys.Template] = " default ",
            [OtpProviderSettingKeys.TemplateLogin] = " login "
        };

        OtpProviderSettingKeys.ResolveTemplate(settings, OtpPurposes.Login).ShouldBe("login");
        OtpProviderSettingKeys.ResolveTemplate(settings, OtpPurposes.Verification).ShouldBe("default");
        OtpProviderSettingKeys.ResolveTemplate(new Dictionary<string, string>(), OtpPurposes.Login).ShouldBeNull();
    }

    [Fact]
    public void Otp_timeout_falls_back_when_setting_is_invalid()
    {
        OtpRequestTimeout.FromSettings(new Dictionary<string, string> { ["TimeoutSeconds"] = "12" })
            .ShouldBe(TimeSpan.FromSeconds(12));
        OtpRequestTimeout.FromSettings(new Dictionary<string, string> { ["TimeoutSeconds"] = "0" })
            .ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void Smtp_setting_parsers_reject_invalid_port_and_flags()
    {
        SmtpEmailSender.TryReadPort(null, out var defaultPort).ShouldBeTrue();
        defaultPort.ShouldBe(25);
        SmtpEmailSender.TryReadPort("587", out var port).ShouldBeTrue();
        port.ShouldBe(587);
        SmtpEmailSender.TryReadPort("not-a-port", out _).ShouldBeFalse();
        SmtpEmailSender.TryReadPort("70000", out _).ShouldBeFalse();

        SmtpEmailSender.TryReadBoolean(null, defaultValue: true, out var defaultFlag).ShouldBeTrue();
        defaultFlag.ShouldBeTrue();
        SmtpEmailSender.TryReadBoolean("false", defaultValue: true, out var parsed).ShouldBeTrue();
        parsed.ShouldBeFalse();
        SmtpEmailSender.TryReadBoolean("yes", defaultValue: false, out _).ShouldBeFalse();
    }

    [Fact]
    public void From_display_name_ignores_placeholder_and_feature_suffix()
    {
        EmailSenderBase.CombineDisplayName("Application", "Account").ShouldBe("Sufi Platform");
        EmailSenderBase.CombineDisplayName("Ops Desk", "Account").ShouldBe("Ops Desk");
        EmailSenderBase.UsefulFromDisplayName("  ").ShouldBeNull();
    }

    [Fact]
    public async Task Recipient_resolver_reindexes_merged_user_ids()
    {
        var userId = Guid.NewGuid();
        var contributor = Substitute.For<INotificationRecipientResolverContributor>();
        contributor.ResolveAsync(Arg.Any<NotificationRecipientRequest>(), Arg.Any<CancellationToken>())
            .Returns(
            [
                new NotificationRecipient { Email = "a@example.com" },
                new NotificationRecipient { UserId = userId, Email = "a@example.com" },
                new NotificationRecipient { UserId = userId, PhoneNumber = "09120000000" }
            ]);

        var resolved = await new DefaultNotificationRecipientResolver([contributor])
            .ResolveAsync(new NotificationRecipientRequest());

        resolved.Count.ShouldBe(1);
        resolved[0].UserId.ShouldBe(userId);
        resolved[0].Email.ShouldBe("a@example.com");
        resolved[0].PhoneNumber.ShouldBe("09120000000");
    }

    [Fact]
    public async Task Notification_publisher_fans_out_addressable_channels_and_skips_telegram()
    {
        var bus = Substitute.For<IDistributedEventBus>();
        var tenant = Substitute.For<ICurrentTenant>();
        var tenantId = Guid.NewGuid();
        tenant.Id.Returns(tenantId);
        var userId = Guid.NewGuid();

        await new DistributedEventNotificationPublisher(bus, tenant).PublishAsync(new NotificationEnvelope
        {
            Channels = NotificationChannels.InApp | NotificationChannels.Email | NotificationChannels.Sms | NotificationChannels.Telegram,
            InboxTitle = "Title",
            InboxBody = "Body",
            Recipients =
            [
                new NotificationRecipient
                {
                    UserId = userId,
                    Email = "a@example.com",
                    PhoneNumber = "09120000000"
                }
            ]
        });

        await bus.Received(1).PublishAsync(Arg.Is<InboxNotificationEto>(eto =>
            eto.TenantId == tenantId && eto.UserIds.Contains(userId)));
        await bus.Received(1).PublishAsync(Arg.Is<SendEmailNotificationEto>(eto =>
            eto.To.Contains("a@example.com")));
        await bus.Received(1).PublishAsync(Arg.Is<SendSmsNotificationEto>(eto =>
            eto.To.Contains("09120000000")));
        await bus.DidNotReceive().PublishAsync(Arg.Any<SendTelegramNotificationEto>());
    }

    [Fact]
    public void Otp_failure_redacts_secrets_before_logging()
    {
        OtpFailureMessages.Redact("token=abcd1234 and code=9999", "abcd1234", "9999")
            .ShouldBe("token=*** and code=***");
    }
}
