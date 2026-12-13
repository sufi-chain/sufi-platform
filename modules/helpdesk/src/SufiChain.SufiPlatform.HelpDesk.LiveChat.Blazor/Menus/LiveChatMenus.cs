namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Menus;

public static class LiveChatMenus
{
    public const string HelpDesk = "SufiHelpDesk";
    public const string GroupName = HelpDesk + ".LiveChat";
    /// <summary>Leaf menu item for the operator chat console (formerly nested under Live Chat).</summary>
    public const string OperatorConsole = GroupName;

    /// <summary>Routable URL for <see cref="OperatorConsole"/> (must match the console <c>@page</c>).</summary>
    public const string OperatorConsoleUrl = "/panel/helpdesk/livechat/console";
}
