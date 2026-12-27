using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public abstract class KnowledgeBasePublicComponentBase : SufiComponentBase
{
    /// <summary>
    /// Non-empty path that tells the Razor endpoint a matched public route handled its own 404.
    /// The rendered not-found body stays; the host does not substitute another page.
    /// </summary>
    public const string HandledNotFoundPath = "/404";

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private bool _notFoundSignaled;

    protected KnowledgeBasePublicComponentBase()
    {
        LocalizationResource = typeof(KnowledgeBaseResource);
    }

    /// <summary>
    /// Call after the not-found state is stored and before the friendly body renders.
    /// A canonical redirect must not call this.
    /// </summary>
    protected void SignalPublicNotFound()
    {
        if (_notFoundSignaled)
        {
            return;
        }

        _notFoundSignaled = true;
        EventHandler<NotFoundEventArgs>? handler = null;
        handler = (_, args) =>
        {
            NavigationManager.OnNotFound -= handler!;
            if (string.IsNullOrEmpty(args.Path))
            {
                args.Path = HandledNotFoundPath;
            }
        };
        NavigationManager.OnNotFound += handler;
        NavigationManager.NotFound();
    }
}
