using Microsoft.AspNetCore.Builder;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

public static class LiveChatEmbedOriginApplicationBuilderExtensions
{
    /// <summary>
    /// Enforces inbox allowed origins. Call this after forwarded headers and before CORS,
    /// so the host origin is the public scheme and a partner origin can pass preflight
    /// even when it is not in the global CORS list.
    /// </summary>
    public static IApplicationBuilder UseLiveChatEmbedOriginEnforcement(this IApplicationBuilder app)
        => app.UseMiddleware<LiveChatEmbedOriginMiddleware>();
}
