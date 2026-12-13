using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class VisitorChatUnavailableStateTests
{
    private const string BlazorProject = "SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor";
    private const string SharedProject = "SufiChain.SufiPlatform.HelpDesk.LiveChat.Domain.Shared";

    [Fact]
    public void Visitor_chat_renders_chat_unavailable_when_inbox_load_fails()
    {
        var razor = Read(BlazorProject, "Pages", "Public", "VisitorChat.razor");
        var codeBehind = Read(BlazorProject, "Pages", "Public", "VisitorChat.razor.cs");

        razor.ShouldContain("_inboxLoadFailed");
        razor.ShouldContain("LiveChat:ChatUnavailable");
        razor.ShouldNotContain("LiveChat:InboxNotFound");
        codeBehind.ShouldContain("LiveChat:ChatUnavailable");
        codeBehind.ShouldContain("LiveChatErrorCodes.InboxNotFound");
    }

    [Fact]
    public void VisitorChat_InboxNotFound_ShowsUnavailableOnly()
    {
        var razor = Read(BlazorProject, "Pages", "Public", "VisitorChat.razor");
        var codeBehind = Read(BlazorProject, "Pages", "Public", "VisitorChat.razor.cs");

        var failedAt = razor.IndexOf("@if (_inboxLoadFailed)", StringComparison.Ordinal);
        var nextAt = razor.IndexOf("else if (_inbox is null)", failedAt, StringComparison.Ordinal);
        failedAt.ShouldBeGreaterThan(0);
        nextAt.ShouldBeGreaterThan(failedAt);
        var failedBranch = razor.Substring(failedAt, nextAt - failedAt);
        failedBranch.ShouldContain("LiveChat:ChatUnavailable");
        failedBranch.ShouldNotContain("LiveChat:OfflineNote");
        failedBranch.ShouldNotContain("RequiresContactForm");
        failedBranch.ShouldNotContain("ChatComposer");
        failedBranch.ShouldNotContain("HasResolvedAgent");

        var headerAt = razor.IndexOf("livechat-visitor-shell__header", StringComparison.Ordinal);
        var headerGate = razor.IndexOf("@if (!_inboxLoadFailed)", StringComparison.Ordinal);
        headerAt.ShouldBeGreaterThan(headerGate);
        headerAt.ShouldBeLessThan(failedAt);

        codeBehind.ShouldNotContain("later visitor empty-state");
        codeBehind.ShouldContain("_inbox = null");
        codeBehind.ShouldContain("_inboxLoadFailed = true");
    }

    [Theory]
    [InlineData("en", "Support chat is unavailable right now.")]
    [InlineData("fa", "گفت‌وگوی پشتیبانی در حال حاضر در دسترس نیست.")]
    [InlineData("ar", "دردشة الدعم غير متاحة حالياً.")]
    [InlineData("es", "El chat de soporte no está disponible en este momento.")]
    public void Localization_has_chat_unavailable(string culture, string expected)
    {
        using var doc = JsonDocument.Parse(Read(SharedProject, "Localization", "LiveChat", culture + ".json"));
        doc.RootElement.GetProperty("texts").GetProperty("LiveChat:ChatUnavailable").GetString().ShouldBe(expected);
        if (culture == "fa")
        {
            expected.ShouldContain("\u200c"); // ZWNJ in گفت‌وگو
        }
    }

    [Theory]
    [InlineData("en", "this tenant's own domains")]
    [InlineData("fa", "دامنه‌های خود همین سازمان")]
    [InlineData("ar", "نطاقات هذه الجهة")]
    [InlineData("es", "dominios de este inquilino")]
    public void Allowed_origin_help_names_the_tenant_sites(string culture, string expected)
    {
        using var doc = JsonDocument.Parse(Read(SharedProject, "Localization", "LiveChat", culture + ".json"));
        var help = doc.RootElement.GetProperty("texts").GetProperty("LiveChat:AllowedOriginsHelp").GetString();
        help.ShouldNotBeNull();
        help.ShouldContain(expected);
        doc.RootElement.GetProperty("texts").GetProperty("LiveChat:AllowedOriginInvalid").GetString().ShouldNotBeNullOrWhiteSpace();
        if (culture == "fa")
        {
            help.ShouldContain("\u200c");
        }
    }

    [Fact]
    public void VisitorChat_TalkToPerson_CallsRequestHuman()
    {
        var razor = Read(BlazorProject, "Pages", "Public", "VisitorChat.razor");
        var codeBehind = Read(BlazorProject, "Pages", "Public", "VisitorChat.razor.cs");

        razor.ShouldContain("LiveChat:TalkToPerson");
        razor.ShouldContain("OnClick=\"@RequestHumanAsync\"");
        razor.ShouldContain("_session.HandoffMode == (int)HandoffMode.Ai");
        codeBehind.ShouldContain("VisitorAppService.RequestHumanAsync");
        codeBehind.ShouldContain("new RequestHumanInput");
        codeBehind.ShouldNotContain("McpServerTool");
    }

    [Theory]
    [InlineData("en", "Talk to a person")]
    [InlineData("fa", "گفت‌وگو با پشتیبان")]
    [InlineData("ar", "التحدث مع شخص")]
    [InlineData("es", "Hablar con una persona")]
    public void Localization_has_talk_to_a_person(string culture, string expected)
    {
        using var doc = JsonDocument.Parse(Read(SharedProject, "Localization", "LiveChat", culture + ".json"));
        var text = doc.RootElement.GetProperty("texts").GetProperty("LiveChat:TalkToPerson").GetString();
        text.ShouldBe(expected);
        if (culture == "fa")
        {
            text.ShouldContain("\u200c");
        }
    }

    private static string Read(string project, params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                new[] { dir.FullName, "modules", "helpdesk", "src", project }
                    .Concat(parts)
                    .ToArray());
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
