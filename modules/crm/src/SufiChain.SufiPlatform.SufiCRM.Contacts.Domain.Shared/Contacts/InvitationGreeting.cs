namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// HDL-19. Invitation copy must not greet an empty first name ("Hello ,").
/// </summary>
public static class InvitationGreeting
{
    public static string Resolve(string? firstName, string? surname, string? displayName = null)
    {
        if (!string.IsNullOrWhiteSpace(firstName))
        {
            return firstName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            return displayName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(surname))
        {
            return surname.Trim();
        }

        return string.Empty;
    }
}
