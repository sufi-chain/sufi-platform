namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public;

/// <summary>
/// Which model route id <see cref="Components.HooshvareModelSelector"/> publishes to its host.
/// The server rejects an explicit route id for a Hooshvare that does not allow user model selection
/// (ModelRouteNotAllowedForHooshvare), so in that case the selector publishes <c>null</c> and the server uses the
/// Hooshvare's default route. See #340.
/// </summary>
public static class HooshvareModelSelection
{
    /// <summary>
    /// The id to publish without a user choice: null when selection is off, otherwise the route id when that
    /// route can be chosen explicitly.
    /// </summary>
    public static Guid? ImplicitModelConfigurationId(bool allowUserModelSelection, Guid? routeId, bool routeIsUserSelectable)
    {
        if (!allowUserModelSelection || routeId is not Guid id || id == Guid.Empty)
        {
            return null;
        }

        return routeIsUserSelectable ? id : null;
    }

    public static bool ShouldRenderPicker(
        bool allowUserModelSelection,
        Guid workspaceId,
        int selectableRouteCount)
    {
        return allowUserModelSelection
            && workspaceId != Guid.Empty
            && selectableRouteCount > 0;
    }
}
