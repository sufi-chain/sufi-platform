namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// Lets a list section place its single Add action in the settings save bar.
/// </summary>
public sealed class ProjectSettingsSectionActions
{
    private readonly Dictionary<string, (string Label, Action Add)> _adds = new(StringComparer.Ordinal);

    public event Action? Changed;

    public bool TryGetAdd(string sectionId, out string label)
    {
        if (_adds.TryGetValue(sectionId, out var entry))
        {
            label = entry.Label;
            return true;
        }

        label = string.Empty;
        return false;
    }

    public void InvokeAdd(string sectionId)
    {
        if (_adds.TryGetValue(sectionId, out var entry))
        {
            entry.Add();
        }
    }

    public void RegisterAdd(string sectionId, string addLabel, Action add)
    {
        if (string.IsNullOrWhiteSpace(sectionId))
        {
            throw new ArgumentException("A section id is required.", nameof(sectionId));
        }

        if (add == null)
        {
            throw new ArgumentNullException(nameof(add));
        }
        if (_adds.TryGetValue(sectionId, out var existing)
            && existing.Label == addLabel
            && existing.Add == add)
        {
            return;
        }

        _adds[sectionId] = (addLabel, add);
        Changed?.Invoke();
    }

    public void Clear(string sectionId)
    {
        if (_adds.Remove(sectionId))
        {
            Changed?.Invoke();
        }
    }
}
