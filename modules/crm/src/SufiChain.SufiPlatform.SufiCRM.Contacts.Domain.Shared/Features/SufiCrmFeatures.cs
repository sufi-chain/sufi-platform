namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Features;

public static class SufiCrmFeatures
{
    public const string GroupName = "SufiCRM";
    public const string Enable = GroupName + ".Enable";
    public const string OnboardingHooshvare = GroupName + ".OnboardingHooshvare";

    /// <summary>
    /// Match or create a CRM contact from a Telegram or email chat sender. Off unless a plan turns it on.
    /// </summary>
    public const string ChannelSenderMatch = GroupName + ".ChannelSenderMatch";
    public const string MaxContacts = GroupName + ".Usage.MaxContacts";
    public const string MaxInvitationsPerMonth = GroupName + ".Usage.MaxInvitationsPerMonth";
}
