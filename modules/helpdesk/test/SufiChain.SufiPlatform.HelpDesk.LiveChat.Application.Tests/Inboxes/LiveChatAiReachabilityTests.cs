using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public class LiveChatAiReachabilityTests
{
    [Fact]
    public void MapToDto_AiOn_StartWithQueue_OperatorToAiOff_ReportsUnreachable_OperatorToAiHandoffDisabled()
    {
        var reachability = LiveChatAiReachabilityRules.Evaluate(
            aiEnabled: true,
            LiveChatInitialHandoffMode.StartWithQueue,
            allowOperatorToAiHandoff: false,
            allowAnonymous: false,
            requireOperatorForAnonymous: true,
            bindingReady: true);

        reachability.State.ShouldBe(LiveChatAiReachability.Unreachable);
        reachability.Reason.ShouldBe(LiveChatAiReachabilityRules.OperatorToAiHandoffDisabled);
    }

    [Fact]
    public void MapToDto_AiOn_Anonymous_RequireOperatorSettingTrue_NotStartWithAi_ReportsUnreachable()
    {
        var reachability = LiveChatAiReachabilityRules.Evaluate(
            aiEnabled: true,
            LiveChatInitialHandoffMode.StartWithQueue,
            allowOperatorToAiHandoff: true,
            allowAnonymous: true,
            requireOperatorForAnonymous: true,
            bindingReady: true);

        reachability.State.ShouldBe(LiveChatAiReachability.Unreachable);
        reachability.Reason.ShouldBe(LiveChatAiReachabilityRules.AnonymousAiRequiresOperator);
    }

    [Fact]
    public void MapToDto_AiOn_BindingNotReady_ReportsUnreachable_MissingWorkspace()
    {
        var reachability = LiveChatAiReachabilityRules.Evaluate(
            aiEnabled: true,
            LiveChatInitialHandoffMode.StartWithAi,
            allowOperatorToAiHandoff: true,
            allowAnonymous: true,
            requireOperatorForAnonymous: true,
            bindingReady: false);

        reachability.State.ShouldBe(LiveChatAiReachability.Unreachable);
        reachability.Reason.ShouldBe(LiveChatAiReachabilityRules.MissingWorkspace);
    }

    [Fact]
    public void MapToDto_AiOn_StartWithAi_ReadyBinding_ReportsReady()
    {
        var reachability = LiveChatAiReachabilityRules.Evaluate(
            aiEnabled: true,
            LiveChatInitialHandoffMode.StartWithAi,
            allowOperatorToAiHandoff: false,
            allowAnonymous: true,
            requireOperatorForAnonymous: true,
            bindingReady: true);

        reachability.State.ShouldBe(LiveChatAiReachability.Ready);
        reachability.Reason.ShouldBeNull();
    }

    [Fact]
    public void MapToDto_AssignsReachabilityFromTheSameRules()
    {
        var source = File.ReadAllText(Path.Combine(
            FindModuleRoot(),
            "src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Application/Inboxes/LiveChatInboxAppService.cs"));
        source.ShouldContain("LiveChatAiReachabilityRules.Evaluate");
        source.ShouldContain("AiReachability = reachability.State");
        var editor = File.ReadAllText(Path.Combine(
            FindModuleRoot(),
            "src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Admin/LiveChatInboxEditorPage.razor"));
        editor.ShouldContain("LiveChat:AiReachability:");
        var list = File.ReadAllText(Path.Combine(
            FindModuleRoot(),
            "src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Components/LiveChatInboxesTab.razor"));
        list.ShouldContain("LiveChat:AiEnabledNotReachable");
    }

    private static string FindModuleRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Application")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("LiveChat module root was not found.");
    }
}
