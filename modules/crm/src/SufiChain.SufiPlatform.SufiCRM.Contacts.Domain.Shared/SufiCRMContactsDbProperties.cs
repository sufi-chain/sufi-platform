namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

public static class SufiCRMContactsDbProperties
{
    public const string ConnectionStringName = "SufiCRMContacts";

    public static string DbTablePrefix { get; set; } = "SufiCRM.Contacts.";

    public static string? DbSchema { get; set; }
}
