namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>
/// Whether the public site should show the visitor-chat launcher.
/// Implemented by LiveChat so CMS delivery does not take a HelpDesk dependency.
/// The result is read per request and is not stored in the site cache.
/// </summary>
public interface IVisitorChatLauncherSource
{
    Task<bool> IsEnabledAsync();
}
