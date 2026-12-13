namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;

public class ChatBlazorPublicOptions
{
    public string HubPath { get; set; } = Services.NavigationChatHubUrlResolver.DefaultHubPath;

    /// <summary>
    /// Absolute base URL the server-side hub client uses, for example <c>http://127.0.0.1:8080</c>.
    /// Empty uses the process listen address. The browser still uses the public site URL.
    /// </summary>
    public string? InternalHubBaseUrl { get; set; }
}
