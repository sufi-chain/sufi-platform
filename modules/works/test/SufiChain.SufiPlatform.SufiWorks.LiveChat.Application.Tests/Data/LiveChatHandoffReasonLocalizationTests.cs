using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Data;

/// <summary>
/// HDL-13: history must show translated reasons, not raw keys.
/// </summary>
public class LiveChatHandoffReasonLocalizationTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Every_handoff_reason_has_a_localized_label(string culture)
    {
        var path = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src",
            "SufiChain.SufiPlatform.SufiWorks.LiveChat.Domain.Shared",
            "Localization",
            "LiveChat",
            culture + ".json"));
        File.Exists(path).ShouldBeTrue(path);
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var texts = doc.RootElement.GetProperty("texts");
        foreach (var reason in Enum.GetValues<LiveChatHandoffReason>())
        {
            var key = "LiveChatHandoffReason:" + reason;
            texts.TryGetProperty(key, out var value).ShouldBeTrue(key + " missing in " + culture);
            value.GetString().ShouldNotBeNullOrWhiteSpace();
            value.GetString().ShouldNotBe(key);
        }
    }
}
