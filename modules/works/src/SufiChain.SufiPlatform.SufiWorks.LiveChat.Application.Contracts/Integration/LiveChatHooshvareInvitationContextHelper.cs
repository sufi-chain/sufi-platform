namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;

/// <summary>
/// Maps CRM invitation context into flat <c>hooshvareContext</c> keys for LiveChat hooshvare runtime requests.
/// </summary>
public static class LiveChatHooshvareInvitationContextHelper
{
    public const string InvitationTokenKey = "invitationToken";
    public const string SessionIdKey = "sessionId";
    public const string ContactIdKey = "contactId";
    public const string ContactNameKey = "contactName";
    public const string FirstNameKey = "firstName";
    public const string SurnameKey = "surname";
    public const string CategoryKey = "category";
    public const string TenantIdKey = "tenantId";
    public const string TenantNameKey = "tenantName";
    public const string PhoneNumberKey = "phoneNumber";
    public const string VisitorLanguageKey = "visitorLanguage";
    public const string IntakeFormRecordIdKey = "intakeFormRecordId";
    public const string IntakeAnswersKey = "intakeAnswers";

    public static IReadOnlyList<string> ContextKeys { get; } =
    [
        InvitationTokenKey,
        SessionIdKey,
        ContactIdKey,
        ContactNameKey,
        FirstNameKey,
        SurnameKey,
        CategoryKey,
        TenantIdKey,
        TenantNameKey,
        PhoneNumberKey,
        VisitorLanguageKey,
        IntakeFormRecordIdKey,
        IntakeAnswersKey
    ];

    /// <summary>
    /// Builds hooshvare context values from a resolved CRM invitation.
    /// </summary>
    public static Dictionary<string, string> BuildContextValues(LiveChatCrmInvitationContextDto context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [ContactIdKey] = context.ContactId.ToString("D"),
            [ContactNameKey] = (context.DisplayName ?? string.Empty).Trim(),
            [InvitationTokenKey] = (context.InvitationToken ?? string.Empty).Trim()
        };

        AddIfPresent(values, FirstNameKey, context.FirstName);
        AddIfPresent(values, SurnameKey, context.Surname);
        AddIfPresent(values, CategoryKey, context.Category);
        AddIfPresent(values, PhoneNumberKey, context.PhoneNumber);
        AddIfPresent(values, TenantNameKey, context.TenantName);

        if (context.TenantId.HasValue && context.TenantId.Value != Guid.Empty)
        {
            values[TenantIdKey] = context.TenantId.Value.ToString("D");
        }

        return values;
    }

    /// <summary>
    /// Returns <c>true</c> when parsed hooshvare context already carries stable contact identity.
    /// </summary>
    public static bool HasRichContactContext(IReadOnlyDictionary<string, string> context)
    {
        if (context.Count == 0)
        {
            return false;
        }

        if (context.TryGetValue(ContactIdKey, out var contactId) &&
            Guid.TryParse(contactId, out var parsedContactId) &&
            parsedContactId != Guid.Empty)
        {
            return true;
        }

        return context.TryGetValue(ContactNameKey, out var contactName) &&
               !string.IsNullOrWhiteSpace(contactName);
    }

    /// <summary>
    /// Reads the invitation token from parsed hooshvare context.
    /// </summary>
    public static bool TryGetInvitationToken(IReadOnlyDictionary<string, string> context, out string token)
    {
        token = string.Empty;
        if (!context.TryGetValue(InvitationTokenKey, out var raw) || string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        token = raw.Trim();
        return true;
    }

    private static void AddIfPresent(IDictionary<string, string> values, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            values[key] = value.Trim();
        }
    }
}
