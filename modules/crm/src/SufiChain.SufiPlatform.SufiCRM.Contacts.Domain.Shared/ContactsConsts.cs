namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

public static class ContactsConsts
{
    public const string CategoryTagScope = "CRM.Contact.Category";
    public const string ShortLinkCreatedByModule = "SufiCRM.Contacts";

    public const int MaxDisplayNameLength = 256;
    public const int MaxFirstNameLength = 128;
    public const int MaxSurnameLength = 128;
    public const int MaxEmailLength = 256;
    public const int MaxPhoneNumberLength = 32;
    public const int MaxTelegramUserIdLength = 32;
    public const int MaxLocationLabelLength = 256;
    public const int MaxInvitationTokenLength = 64;
    public const int MaxShortUrlLength = 2048;

    public const int DefaultNearestRadiusKm = 50;
    public const int DefaultNearestMaxResults = 20;

    public const int DefaultInvitationExpirationDays = 30;

    /// <summary>Largest contact CSV the import dialog and the server will accept.</summary>
    public const int MaxImportFileBytes = 10 * 1024 * 1024;

    /// <summary>Shown in the localized file-size error. Matches <see cref="MaxImportFileBytes"/>.</summary>
    public const string MaxImportFileSizeLabel = "10 MB";
}
