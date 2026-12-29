using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public class ChatHttpAuthorizationAlignmentTests
{
    [Fact]
    public void Message_and_session_http_gates_match_the_app_services()
    {
        var messages = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.HttpApi", "Controllers", "ChatMessageController.cs");
        messages.ShouldContain("[AllowAnonymous]");
        messages.ShouldContain("[Authorize]");
        messages.ShouldNotContain("[Authorize(ChatPermissions.Messages.Send)]");
        messages.ShouldNotContain("[Authorize(ChatPermissions.Messages.Default)]");

        var sessions = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.HttpApi", "Controllers", "ChatSessionController.cs");
        sessions.ShouldContain("[AllowAnonymous]");
        sessions.ShouldContain("[Authorize(ChatPermissions.Inbox.User)]");
        var mySessions = Slice(sessions, "GetMySessionsAsync", "GetOrCreateDirectSessionAsync");
        mySessions.ShouldContain("ChatPermissions.Inbox.User");
        mySessions.ShouldNotContain("ChatPermissions.Sessions.Default");
        var createGroup = Slice(sessions, "[HttpPost(\"groups\")]", "[HttpPost(\"{sessionId}/join\")]");
        createGroup.ShouldContain("ChatPermissions.Sessions.CreateGroup");
        createGroup.ShouldNotContain("ChatPermissions.Inbox.User");

        var upload = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.HttpApi", "Controllers", "ChatComposerUploadController.cs");
        upload.ShouldContain("[AllowAnonymous]");
        upload.ShouldNotContain("[Authorize(ChatPermissions.Messages.Send)]");

        var assistant = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.HttpApi", "Controllers", "ChatAssistantController.cs");
        assistant.ShouldContain("[Authorize(ChatPermissions.Inbox.User)]");
        assistant.ShouldNotContain("[Authorize(ChatPermissions.Messages.Send)]");

        var httpApi = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.HttpApi", "SufiComChatHttpApiModule.cs");
        httpApi.ShouldContain("typeof(IEmptyAssistantSessionAppService)");
        httpApi.ShouldContain("typeof(IChatAssistantWorkspaceResolver)");

        var defaultResolver = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "AiUsage", "DefaultChatAssistantWorkspaceResolver.cs");
        defaultResolver.ShouldContain("[RemoteService(false)]");
        var sufiResolver = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "AiUsage", "SufiAIChatAssistantWorkspaceResolver.cs");
        sufiResolver.ShouldContain("[RemoteService(false)]");
    }

    [Fact]
    public void Timeout_validation_is_localized()
    {
        var source = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Application", "Settings", "ChatTimeoutSettingsAppService.cs");
        source.ShouldContain("Settings:Chat:Timeouts:OutOfRange");
        source.ShouldNotContain("Response wait seconds must be between");

        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Domain.Shared", "Localization", "Chat", culture + ".json");
            json.ShouldContain("\"Settings:Chat:Timeouts:OutOfRange\"");
        }
    }

    [Fact]
    public void Messenger_pages_do_not_emit_chat_debug_logs()
    {
        var host = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Blazor", "Pages", "ChatMessengerHostBase.cs");
        var page = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Blazor", "Pages", "ChatMessengerPage.razor.cs");
        host.ShouldNotContain("[CHAT DEBUG]");
        page.ShouldNotContain("[CHAT DEBUG]");
    }

    [Fact]
    public void Messenger_checks_that_the_hooshvare_permission_exists_before_granting_shortcuts()
    {
        var host = ReadModuleFile("chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Blazor", "Pages", "ChatMessengerHostBase.cs");
        var init = Slice(host, "protected override async Task OnInitializedAsync()", "MessengerState.Reset();");

        init.ShouldContain("GetPolicyAsync(AIHooshvarePermissions.Use) != null");
        init.IndexOf("GetPolicyAsync(AIHooshvarePermissions.Use)", StringComparison.Ordinal)
            .ShouldBeLessThan(init.IndexOf("IsGrantedAsync(AIHooshvarePermissions.Use)", StringComparison.Ordinal));
    }

    private static string Slice(string source, string start, string end)
    {
        var startIndex = source.IndexOf(start, StringComparison.Ordinal);
        startIndex.ShouldBeGreaterThanOrEqualTo(0);
        var endIndex = source.IndexOf(end, startIndex + start.Length, StringComparison.Ordinal);
        endIndex.ShouldBeGreaterThan(startIndex);
        return source.Substring(startIndex, endIndex - startIndex);
    }

    private static string ReadModuleFile(params string[] relativeParts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(new[] { directory.FullName, "modules", "com" }.Concat(relativeParts).ToArray());
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join("/", relativeParts));
    }
}
