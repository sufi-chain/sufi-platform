namespace SufiChain.SufiPlatform.HelpDesk.Permissions;

public static class HelpDeskPermissions
{
    public const string GroupName = "SufiHelpDesk";

    public static class Tags
    {
        public const string Default = GroupName + ".Tags";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
    }

    public static class Settings
    {
        public const string Manage = GroupName + ".Settings";
    }

    public static class Projects
    {
        public const string Default = GroupName + ".Projects";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
        public const string ManageLanguages = Default + ".ManageLanguages";
        public const string ManageAIWorkspaces = Default + ".ManageAIWorkspaces";

        /// <summary>
        /// Opens every HelpDesk project. Project grants are not required.
        /// The permission seed grants this to the admin role. A renamed role works when it holds this permission.
        /// </summary>
        public const string ViewAll = Default + ".ViewAll";
    }

    public static class Budgets
    {
        public const string Default = GroupName + ".Budgets";
        public const string Manage = Default + ".Manage";
        public const string ManageRates = Default + ".ManageRates";
    }

    public static string[] GetAll()
    {
        return
        [
            Tags.Default,
            Tags.Create,
            Tags.Edit,
            Tags.Delete,
            Projects.Default,
            Projects.Create,
            Projects.Edit,
            Projects.Delete,
            Projects.ManageLanguages,
            Projects.ManageAIWorkspaces,
            Projects.ViewAll,
            Budgets.Default,
            Budgets.Manage,
            Budgets.ManageRates,
            Settings.Manage
        ];
    }
}
