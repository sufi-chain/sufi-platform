using System;

namespace SufiChain.SufiTheme.Blazor.Components.User;

public static class BackToHostNavigation
{
    public const string Path = "/account/back-to-host";

    public static bool IsBackToHost(string? url) =>
        string.Equals(url?.TrimEnd('/'), Path, StringComparison.OrdinalIgnoreCase);
}
