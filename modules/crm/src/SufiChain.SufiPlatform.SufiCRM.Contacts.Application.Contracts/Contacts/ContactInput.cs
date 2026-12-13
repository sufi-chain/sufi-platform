namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// Trims contact text before it is saved. A whitespace-only display name is empty afterwards.
/// </summary>
public static class ContactInput
{
    public static bool TryNormalize(CreateUpdateContactDto input)
    {
        input.DisplayName = input.DisplayName?.Trim() ?? string.Empty;
        input.FirstName = TrimOrNull(input.FirstName);
        input.Surname = TrimOrNull(input.Surname);
        input.Email = TrimOrNull(input.Email);
        input.PhoneNumber = TrimOrNull(input.PhoneNumber);
        input.LocationLabel = TrimOrNull(input.LocationLabel);
        return input.DisplayName.Length > 0;
    }

    public static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
