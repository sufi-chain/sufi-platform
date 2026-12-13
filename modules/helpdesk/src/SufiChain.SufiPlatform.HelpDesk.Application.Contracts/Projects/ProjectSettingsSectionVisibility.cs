namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// Whether a contributor section is shown, disabled, or omitted.
/// </summary>
public enum ProjectSettingsContributorAvailability
{
    Hidden = 0,

    /// <summary>The edition turned the feature off. The section stays in the rail with a reason.</summary>
    Disabled = 1,

    Shown = 2
}

/// <summary>
/// Permission and feature gate for a project settings section.
/// A denied permission and a failed check hide the section.
/// An edition that turns the feature off keeps the section and marks it disabled.
/// </summary>
public static class ProjectSettingsSectionVisibility
{
    public static async Task<bool> AllowAsync(string? permission, Func<string, Task<bool>> isGranted)
    {
        if (isGranted == null)
        {
            throw new ArgumentNullException(nameof(isGranted));
        }

        if (string.IsNullOrWhiteSpace(permission))
        {
            return false;
        }

        try
        {
            return await isGranted(permission);
        }
        catch
        {
            return false;
        }
    }

    public static async Task<bool> IsContributorVisibleAsync(
        ProjectSettingsTabDefinition? definition,
        Func<string, Task<bool>> isGranted,
        Func<string, Task<bool>> isFeatureEnabled)
    {
        var availability = await ResolveContributorAsync(definition, isGranted, isFeatureEnabled);
        return availability == ProjectSettingsContributorAvailability.Shown;
    }

    public static async Task<ProjectSettingsContributorAvailability> ResolveContributorAsync(
        ProjectSettingsTabDefinition? definition,
        Func<string, Task<bool>> isGranted,
        Func<string, Task<bool>> isFeatureEnabled)
    {
        if (isGranted == null)
        {
            throw new ArgumentNullException(nameof(isGranted));
        }

        if (isFeatureEnabled == null)
        {
            throw new ArgumentNullException(nameof(isFeatureEnabled));
        }

        if (definition == null
            || string.IsNullOrWhiteSpace(definition.Id)
            || string.IsNullOrWhiteSpace(definition.Icon)
            || definition.ComponentType == null)
        {
            return ProjectSettingsContributorAvailability.Hidden;
        }

        if (!await HasPermissionAsync(definition, isGranted))
        {
            return ProjectSettingsContributorAvailability.Hidden;
        }

        if (string.IsNullOrWhiteSpace(definition.Feature))
        {
            return ProjectSettingsContributorAvailability.Shown;
        }

        try
        {
            if (!await isFeatureEnabled(definition.Feature))
            {
                return ProjectSettingsContributorAvailability.Disabled;
            }
        }
        catch
        {
            return ProjectSettingsContributorAvailability.Hidden;
        }

        return ProjectSettingsContributorAvailability.Shown;
    }

    private static async Task<bool> HasPermissionAsync(
        ProjectSettingsTabDefinition definition,
        Func<string, Task<bool>> isGranted)
    {
        if (!string.IsNullOrWhiteSpace(definition.Permission))
        {
            return await AllowAsync(definition.Permission, isGranted);
        }

        if (definition.AnyPermissions is not { Length: > 0 })
        {
            return false;
        }

        foreach (var permission in definition.AnyPermissions)
        {
            if (await AllowAsync(permission, isGranted))
            {
                return true;
            }
        }

        return false;
    }
}
