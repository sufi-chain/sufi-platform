namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;

public static class KnowledgeBasePermissions
{
    public const string GroupName = "SufiHelpDesk.KnowledgeBase";

    public static class Articles
    {
        public const string Default = GroupName + ".Articles";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
        public const string Publish = Default + ".Publish";
        public const string ViewHistory = Default + ".ViewHistory";
        public const string Restore = Default + ".Restore";
        public const string Index = Default + ".Index";
        public const string AiModerator = Default + ".AiModerator";
        public const string ManageAttachments = Default + ".ManageAttachments";
        public const string ImportFiles = Default + ".ImportFiles";
    }

    public static class Projects
    {
        public const string Default = GroupName + ".Projects";
        public const string ManageStorage = Default + ".ManageStorage";
    }

    public static string[] GetAll()
    {
        return
        [
            Articles.Default,
            Articles.Create,
            Articles.Edit,
            Articles.Delete,
            Articles.Publish,
            Articles.ViewHistory,
            Articles.Restore,
            Articles.Index,
            Articles.AiModerator,
            Articles.ManageAttachments,
            Articles.ImportFiles,
            Projects.Default,
            Projects.ManageStorage
        ];
    }
}
