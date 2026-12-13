using System;
using System.Globalization;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Components;

/// <summary>
/// Dirty-close guard for the contact create/edit dialog.
/// A clean form closes. A dirty form asks first. Save closes without asking.
/// The map picker is a separate dialog and does not use this guard.
/// </summary>
public sealed class ContactEditCloseGuard
{
    private string _baseline = string.Empty;
    private bool _confirming;

    public void Capture(string? snapshot) => _baseline = snapshot ?? string.Empty;

    public bool IsDirty(string? snapshot) =>
        !string.Equals(_baseline, snapshot ?? string.Empty, StringComparison.Ordinal);

    public static string Snapshot(CreateUpdateContactDto model)
    {
        return string.Join('\u001f',
            model.DisplayName ?? string.Empty,
            model.FirstName ?? string.Empty,
            model.Surname ?? string.Empty,
            model.Email ?? string.Empty,
            model.PhoneNumber ?? string.Empty,
            model.Latitude?.ToString("R", CultureInfo.InvariantCulture) ?? string.Empty,
            model.Longitude?.ToString("R", CultureInfo.InvariantCulture) ?? string.Empty,
            model.LocationLabel ?? string.Empty);
    }

    public async Task<bool> TryCloseAsync(string? snapshot, Func<Task<bool>> confirm, bool saved)
    {
        if (saved || !IsDirty(snapshot) || _confirming)
        {
            return true;
        }

        _confirming = true;
        try
        {
            return await confirm();
        }
        finally
        {
            _confirming = false;
        }
    }
}
