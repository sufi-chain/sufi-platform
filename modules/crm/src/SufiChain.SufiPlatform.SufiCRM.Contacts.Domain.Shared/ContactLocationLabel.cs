using System.Globalization;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

/// <summary>
/// A map pick has coordinates and often no place name.
/// The label stays editable and starts as those coordinates.
/// </summary>
public static class ContactLocationLabel
{
    public static string FromPick(string? label, double latitude, double longitude)
    {
        if (!string.IsNullOrWhiteSpace(label))
        {
            return label.Trim();
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0:0.######}, {1:0.######}",
            latitude,
            longitude);
    }
}
