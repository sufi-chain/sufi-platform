using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Articles;

/// <summary>
/// Bounds one article-editor AI turn (HDK-08).
/// A slow or hung model call used to keep the editor on "Thinking" with no error.
/// The wait follows the chat reply-wait setting, with a floor of <see cref="MinimumWait"/>.
/// </summary>
public static class ArticleEditorAiTurn
{
    /// <summary>
    /// The editor waits at least this long: model calls of one to two minutes are normal for a
    /// long article, and the chat default of 45 seconds would cut them off.
    /// </summary>
    public static readonly TimeSpan MinimumWait = TimeSpan.FromSeconds(120);

    public static TimeSpan ResolveTimeout(string? rawSettingValue)
    {
        var wait = ChatAiResponseWait.Resolve(rawSettingValue);
        return wait < MinimumWait ? MinimumWait : wait;
    }

    /// <summary>
    /// Waits for <paramref name="turn"/> for at most <paramref name="timeout"/>.
    /// Throws <see cref="TimeoutException"/> when the turn is still running; the turn itself is
    /// not cancelled, and a late fault is logged instead of staying unobserved.
    /// </summary>
    public static async Task<T> WaitAsync<T>(Task<T> turn, TimeSpan timeout, ILogger? logger = null)
    {
        var completed = await Task.WhenAny(turn, Task.Delay(timeout));
        if (completed == turn)
        {
            return await turn;
        }

        _ = turn.ContinueWith(
            faulted => logger?.LogWarning(faulted.Exception, "A late KB editor AI turn failed after its wait timed out."),
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
        throw new TimeoutException("The KB editor AI turn did not finish before the reply wait ended.");
    }

    /// <summary>
    /// True when <paramref name="exception"/> is the wait timing out, including when a caller
    /// wrapped it in an aggregate.
    /// </summary>
    public static bool IsTimeout(Exception exception)
    {
        return exception is TimeoutException ||
               (exception is AggregateException aggregate && aggregate.InnerExceptions.Any(IsTimeout));
    }
}
