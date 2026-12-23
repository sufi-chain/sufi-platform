using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Settings.Localization;

namespace SufiChain.SufiPlatform.Settings.Blazor.Settings;

/// <summary>
/// Builds the settings sections a caller is allowed to see.
/// A contributor that denies access adds no section.
/// A contributor that throws, or that exceeds <see cref="DefaultContributorTimeout"/>,
/// stays in the list as an unavailable section. Other contributors are not dropped.
/// Contributors run one after another so a Blazor Server circuit keeps one EF Core
/// <c>DbContext</c> operation in flight.
/// </summary>
public static class SettingsGroupCatalog
{
    public static readonly TimeSpan DefaultContributorTimeout = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan SlowContributor = TimeSpan.FromSeconds(1);

    public static async Task<IReadOnlyList<SettingComponentGroup>> LoadAsync(
        IEnumerable<ISettingComponentContributor> contributors,
        IServiceProvider serviceProvider,
        TimeSpan? contributorTimeout = null,
        ILogger? logger = null)
    {
        var budget = contributorTimeout ?? DefaultContributorTimeout;
        logger ??= serviceProvider.GetService(typeof(ILoggerFactory)) is ILoggerFactory factory
            ? factory.CreateLogger(nameof(SettingsGroupCatalog))
            : null;
        var loaded = new List<IReadOnlyList<SettingComponentGroup>>();
        var index = 0;
        foreach (var contributor in contributors)
        {
            loaded.Add(await LoadContributorAsync(contributor, serviceProvider, budget, logger, index));
            index++;
        }

        var context = new SettingComponentCreationContext(serviceProvider);
        foreach (var groups in loaded)
        {
            context.Groups.AddRange(groups);
        }

        context.Normalize();
        return context.Groups.ToList();
    }

    private static async Task<IReadOnlyList<SettingComponentGroup>> LoadContributorAsync(
        ISettingComponentContributor contributor,
        IServiceProvider serviceProvider,
        TimeSpan budget,
        ILogger? logger,
        int index)
    {
        var context = new SettingComponentCreationContext(serviceProvider);
        var started = Stopwatch.GetTimestamp();
        try
        {
            var allowed = await contributor.CheckPermissionsAsync(context).WaitAsync(budget);
            if (!allowed)
            {
                LogDuration(logger, contributor, started);
                return [];
            }

            var elapsed = Stopwatch.GetElapsedTime(started);
            var remaining = budget - elapsed;
            if (remaining <= TimeSpan.Zero)
            {
                return Unavailable(contributor, index, logger, started, budget, null, serviceProvider);
            }

            await contributor.ConfigureAsync(context).WaitAsync(remaining);
            LogDuration(logger, contributor, started);
            return context.Groups;
        }
        catch (Exception exception)
        {
            return Unavailable(contributor, index, logger, started, budget, exception, serviceProvider);
        }
    }

    private static void LogDuration(ILogger? logger, ISettingComponentContributor contributor, long started)
    {
        var elapsed = Stopwatch.GetElapsedTime(started);
        if (logger != null && elapsed >= SlowContributor)
        {
            logger.LogInformation(
                "Settings group {Contributor} took {ElapsedMs} ms.",
                contributor.GetType().Name,
                elapsed.TotalMilliseconds);
        }
    }

    private static IReadOnlyList<SettingComponentGroup> Unavailable(
        ISettingComponentContributor contributor,
        int index,
        ILogger? logger,
        long started,
        TimeSpan budget,
        Exception? exception,
        IServiceProvider serviceProvider)
    {
        var elapsed = Stopwatch.GetElapsedTime(started);
        logger?.LogWarning(
            exception,
            "Settings group {Contributor} stayed visible as unavailable after {ElapsedMs} ms (budget {BudgetMs} ms).",
            contributor.GetType().Name,
            elapsed.TotalMilliseconds,
            budget.TotalMilliseconds);
        var localizer = serviceProvider.GetService(typeof(IStringLocalizer<SufiSettingsResource>))
            as IStringLocalizer<SufiSettingsResource>;
        var displayName = localizer?["SectionUnavailable"].Value;
        if (string.IsNullOrWhiteSpace(displayName) || displayName == "SectionUnavailable")
        {
            displayName = contributor.GetType().Name;
        }

        return
        [
            new SettingComponentGroup
            {
                Id = "unavailable-" + index + "-" + contributor.GetType().Name,
                DisplayName = displayName,
                Icon = "alert-circle",
                Unavailable = true,
                ReadOnly = true,
                Order = 10000 + index,
                ComponentType = typeof(SettingComponentGroup)
            }
        ];
    }
}
