using SufiChain.SufiPlatform.SufiWorks.LiveChat.Ticketing;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ticketing;

/// <summary>
/// Default <see cref="ILiveChatTicketBridge"/>: returns <c>IsAvailable = false</c> so the
/// create-ticket action degrades gracefully when the Ticketing module (M2) is not
/// installed — no exception, no hard dependency. The host replaces this via
/// <c>[Dependency(ReplaceServices = true)]</c> with a real implementation that calls
/// <c>ITicketAppService.CreateTicketFromChatAsync</c>.
/// </summary>
public class NullLiveChatTicketBridge : ILiveChatTicketBridge, ISingletonDependency
{
    public bool IsAvailable => false;

    public Task<CreatedTicketFromChatResult> CreateFromChatAsync(
        CreateTicketFromChatRequest request,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new CreatedTicketFromChatResult
        {
            IsAvailable = false,
            Created = false,
            Message = "Ticketing module is not installed."
        });
    }
}
