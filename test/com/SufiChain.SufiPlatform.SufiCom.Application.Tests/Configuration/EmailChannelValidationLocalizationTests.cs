using System.IO;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Application.Tests.Configuration;

public class EmailChannelValidationLocalizationTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Email_channel_validation_keys_exist(string culture)
    {
        var json = ReadLocalization(culture);
        json.ShouldContain("\"EmailConnector:InvalidReplyTo\"");
        json.ShouldContain("\"EmailConnector:FromAddressRequired\"");
        json.ShouldContain("\"EmailConnector:SmtpHostRequired\"");
        json.ShouldContain("\"EmailConnector:SmtpPortInvalid\"");
        json.ShouldContain("\"EmailConnector:InboundProtocolRequired\"");
        json.ShouldContain("\"EmailConnector:InboundHostRequired\"");
        json.ShouldContain("\"EmailConnector:InboundPortInvalid\"");
        json.ShouldContain("\"EmailConnector:InboundUserNameRequired\"");
    }

    private static string ReadLocalization(string culture)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "modules",
                "com",
                "src",
                "SufiChain.SufiPlatform.SufiCom.Domain.Shared",
                "Localization",
                "SufiCom",
                culture + ".json");
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(culture + ".json");
    }
}
