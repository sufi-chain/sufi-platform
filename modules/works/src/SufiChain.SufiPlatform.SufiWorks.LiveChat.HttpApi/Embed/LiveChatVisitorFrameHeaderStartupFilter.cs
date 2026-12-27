using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

/// <summary>
/// Runs outside the security-header middleware so the visitor page can drop
/// <c>X-Frame-Options: SAMEORIGIN</c> after that middleware writes it.
/// Framing is then decided only by the page's <c>frame-ancestors</c> list.
/// </summary>
public class LiveChatVisitorFrameHeaderStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (LiveChatEmbedOriginPolicy.IsVisitorChatPage(context.Request.Path.Value))
                {
                    context.Response.OnStarting(() =>
                    {
                        context.Response.Headers.Remove(HeaderNames.XFrameOptions);
                        return Task.CompletedTask;
                    });
                }

                await nextMiddleware(context);
            });
            next(app);
        };
    }
}
