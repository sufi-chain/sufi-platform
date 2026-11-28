using System;
using Microsoft.Extensions.DependencyInjection;

namespace SufiChain.SufiPlatform.UI.Layout;

/// <summary>
/// Lets a page hide the global AI launcher without referencing the AI module.
/// The launcher reads <see cref="IsSuppressed"/>. A host with no registration leaves the launcher unchanged.
/// </summary>
public interface IAiLauncherSuppression
{
    bool IsSuppressed { get; }

    IDisposable Suppress();
}

public static class AiLauncherSuppression
{
    public static IDisposable? Begin(IServiceProvider? services) =>
        services?.GetService<IAiLauncherSuppression>()?.Suppress();
}
