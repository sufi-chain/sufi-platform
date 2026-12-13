namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// Compatibility target for the removed standalone live-chat inboxes page.
/// One project the user can open uses the project settings section query.
/// Every other count returns to the project list with a notice.
/// </summary>
public static class LegacyLiveChatInboxesRoute
{
    public const string Path = "/panel/admin/helpdesk/inboxes";

    public const string ProjectsPath = "/panel/admin/helpdesk/projects";

    public const string NoticeQueryParameter = "inboxesMoved";

    public const string NoticeQueryValue = "1";

    public static string ProjectsListWithNotice { get; } =
        ProjectsPath + "?" + NoticeQueryParameter + "=" + NoticeQueryValue;

    public static string Resolve(long accessibleProjectCount, Guid? onlyProjectId)
    {
        if (accessibleProjectCount == 1 && onlyProjectId is Guid projectId && projectId != Guid.Empty)
        {
            return ProjectSettingsSections.SettingsPath(projectId)
                + "?"
                + ProjectSettingsSections.SettingsQueryParameter
                + "="
                + ProjectSettingsSections.LiveChatInboxes;
        }

        return ProjectsListWithNotice;
    }
}
