using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

/// <summary>
/// COM-18. The Telegram connections page must load on first paint, catch prepare failures,
/// reject duplicates in the app service, and offer Delete with a confirm.
/// </summary>
public class TelegramConnectionsCom18Tests
{
    [Fact]
    public void Page_loads_in_OnInitializedAsync()
    {
        var source = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "TelegramConnections.razor.cs"));
        source.ShouldContain("OnInitializedAsync");
        source.ShouldContain("LoadAsync()");
        source.ShouldNotContain("override async Task OnAfterRenderAsync");
        source.ShouldNotContain("if (firstRender)");
        source.ShouldContain("HandleErrorAsync");
        source.ShouldContain("DeleteAsync");
        source.ShouldContain("Message.ConfirmAsync");
    }

    [Fact]
    public void Markup_has_delete_action()
    {
        var source = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "TelegramConnections.razor"));
        source.ShouldContain("DeleteAsync");
        source.ShouldContain("TelegramConnections:Delete");
        source.ShouldContain("_canManage");
        source.ShouldContain("_canConnect");
        source.ShouldContain("_canDisconnect");
        source.ShouldContain("AuthStateLabel");
        source.ShouldNotContain(">@conn.AuthState</SbBadge>");
    }

    [Fact]
    public void App_service_rejects_duplicates_and_wraps_prepare_failures()
    {
        var source = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Application", "Connections", "TelegramConnectionAppService.cs"));
        source.ShouldContain("EnsureUniqueNameAndPhoneAsync");
        source.ShouldContain("TelegramConnectionDuplicate");
        source.ShouldContain("TelegramGatewayUnavailable");
        source.ShouldContain("catch (Exception ex) when (ex is not BusinessException)");
    }

    private static string FindRepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var nested = Path.Combine(new[] { dir.FullName, "modules", "com" }.Concat(parts).ToArray());
            if (File.Exists(nested))
            {
                return nested;
            }

            var path = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
