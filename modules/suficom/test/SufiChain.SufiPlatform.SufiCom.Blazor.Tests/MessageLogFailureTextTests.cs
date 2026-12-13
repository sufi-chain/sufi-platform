using SufiChain.SufiPlatform.SufiCom.Communication;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class MessageLogFailureTextTests
{
    [Fact]
    public void FeatureDisabled_SkippedRow_HasFailureCode()
    {
        var email = Read("src/SufiChain.SufiPlatform.SufiCom.Application/Notifications/SendEmailNotificationEtoHandler.cs");
        var sms = Read("src/SufiChain.SufiPlatform.SufiCom.Application/Notifications/SendSmsNotificationEtoHandler.cs");
        email.ShouldContain("failureCode: \"FeatureDisabled\"");
        email.ShouldContain("\"ProviderRequestFailed\"");
        sms.ShouldContain("failureCode: \"FeatureDisabled\"");
        sms.ShouldContain("failureCode: \"NoRecipients\"");
    }

    [Fact]
    public void MessageLogs_FaCulture_ShowsPersianFailureReason()
    {
        var fa = Read("src/SufiChain.SufiPlatform.SufiCom.Domain.Shared/Localization/SufiCom/fa.json");
        var key = "MessageLogs:Failure:FeatureDisabled";
        var value = Value(fa, key);
        value.ShouldContain("خاموش");
        var shown = MessageLogFailureText.Display(
            MessageLogFailureText.FeatureDisabled,
            "Email feature is disabled.",
            code => code == key ? value : code);
        shown.ShouldBe(value);
        shown.ShouldNotBe("Email feature is disabled.");
    }

    [Fact]
    public void MessageLogs_UnknownCode_FallsBackToStoredText()
    {
        MessageLogFailureText.Display("SomeOldCode", "Email feature is disabled.", code => code)
            .ShouldBe("Email feature is disabled.");
    }

    private static string Value(string json, string key)
    {
        var marker = $"\"{key}\": \"";
        var start = json.IndexOf(marker, StringComparison.Ordinal);
        start.ShouldBeGreaterThan(-1);
        start += marker.Length;
        var end = json.IndexOf('"', start);
        return json[start..end];
    }

    private static string Read(params string[] parts)
    {
        var relative = Path.Combine(parts);
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var nested = Path.Combine(dir.FullName, "modules", "suficom", relative);
            if (File.Exists(nested))
            {
                return File.ReadAllText(nested);
            }

            var path = Path.Combine(dir.FullName, relative);
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
