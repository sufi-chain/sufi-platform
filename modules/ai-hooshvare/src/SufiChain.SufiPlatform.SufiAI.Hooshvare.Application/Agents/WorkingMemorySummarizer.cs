using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public interface IWorkingMemorySummarizer
{
    Task<string> SummarizeAsync(string workspaceName, string? priorSummary, string transcript, CancellationToken cancellationToken = default);
}

/// <summary>
/// Asks the workspace chat model for a short summary. A failed or empty model reply
/// falls back to the tail of the transcript, not the fixed percent template.
/// The cheaper-model choice is still open (epic #310).
/// </summary>
public class WorkingMemorySummarizer : IWorkingMemorySummarizer, ITransientDependency
{
    public const string Marker = "Working memory:";

    private readonly ISufiAIChatAppService _chat;

    public WorkingMemorySummarizer(ISufiAIChatAppService chat)
    {
        _chat = chat;
    }

    public virtual async Task<string> SummarizeAsync(
        string workspaceName,
        string? priorSummary,
        string transcript,
        CancellationToken cancellationToken = default)
    {
        var fallback = Extractive(priorSummary, transcript);
        if (string.IsNullOrWhiteSpace(workspaceName) || string.IsNullOrWhiteSpace(transcript))
        {
            return fallback;
        }

        try
        {
            var reply = await _chat.SendMessageAsync(new SufiAISendChatMessageInput
            {
                WorkspaceName = workspaceName,
                Message = "Summarize the conversation for the next turn. Keep facts, names, and decisions. Reply in the user's language. Do not call tools.\n\n"
                    + transcript,
                Temperature = 0,
                MaxTokens = 220,
                AllowedMcpToolNames = new List<string>()
            }, cancellationToken);
            var text = reply.Message?.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                return fallback;
            }

            return HooshvareRagRuntimeOptionsDefaults.CapSessionMemory(Marker + "\n" + text)
                ?? Marker + "\n" + text;
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    public static string Extractive(string? priorSummary, string transcript)
    {
        var body = string.IsNullOrWhiteSpace(transcript) ? priorSummary ?? string.Empty : transcript.Trim();
        if (body.Length > 1200)
        {
            body = body[^1200..];
        }

        return HooshvareRagRuntimeOptionsDefaults.CapSessionMemory(Marker + "\n" + body)
            ?? Marker + "\n" + body;
    }
}
