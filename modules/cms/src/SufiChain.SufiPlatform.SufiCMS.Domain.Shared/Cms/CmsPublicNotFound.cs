namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// .NET 10 static SSR cooperates with status-code re-execution by discarding a matched
/// component's buffered HTML and clearing Content-Type when the response is already 404
/// and no not-found path was supplied. A public CMS slug is a matched route, so that
/// path has to be set or the browser receives an empty, header-inconsistent 404.
/// </summary>
public static class CmsPublicNotFound
{
    /// <summary>
    /// Non-empty path that tells the Razor component endpoint the 404 render was handled.
    /// The host page at this path is not substituted; the CMS body rendered for the slug stays.
    /// </summary>
    public const string HandledPath = "/404";

    public static string MarkHandled(string? path) =>
        string.IsNullOrEmpty(path) ? HandledPath : path;

    /// <summary>
    /// Mirrors <c>RazorComponentEndpointInvoker</c>: an unhandled 404 is not flushed so status-code
    /// pages can re-execute. This host does not re-execute CMS routes.
    /// </summary>
    public static bool EndpointDiscardsBufferedBody(int statusCode, string? notFoundPath, bool isReExecuted) =>
        statusCode == 404 && !isReExecuted && string.IsNullOrEmpty(notFoundPath);

    /// <summary>
    /// 404 is applied by <c>NavigationManager.NotFound()</c> after the path is marked.
    /// Writing it during the component render is what makes the endpoint drop the body.
    /// </summary>
    public static bool AssignsHttpStatusDuringRender(int statusCode) => statusCode != 404;
}
