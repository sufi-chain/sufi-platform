using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

/// <summary>Shared localized activity presentation for timelines and editor thinking bubbles.</summary>
public abstract class ChatAssistantProgressComponentBase : ChatPublicComponentBase
{
    private IReadOnlyList<ChatAssistantProgressStep> _progressSnapshot =
        Array.Empty<ChatAssistantProgressStep>();
    [Parameter]
    public IReadOnlyList<ChatAssistantProgressStep> AiProgressSteps { get; set; } =
        Array.Empty<ChatAssistantProgressStep>();
    protected bool HasActiveProgressStep =>
        GetProgressSnapshot().Any(IsProgressStarted);

    /// <summary>
    /// Recent progress rows only — keeps cognitive load low on long MCP loops.
    /// </summary>
    protected IReadOnlyList<ChatAssistantProgressStep> VisibleProgressSteps
    {
        get
        {
            const int maxVisible = 6;
            var ordered = GetProgressSnapshot()
                .OrderBy(step => step.OccurredAt)
                .ThenBy(step => step.Key, StringComparer.Ordinal)
                .ToList();

            if (ordered.Count <= maxVisible)
            {
                return ordered;
            }

            return ordered.Skip(ordered.Count - maxVisible).ToList();
        }
    }

    protected virtual string GetProgressHeadline()
    {
        var active = VisibleProgressSteps.LastOrDefault(IsProgressStarted);
        if (active != null)
        {
            return GetProgressLabel(active);
        }

        var failed = VisibleProgressSteps.LastOrDefault(IsProgressFailed);
        if (failed != null)
        {
            return GetProgressLabel(failed);
        }

        var last = VisibleProgressSteps.LastOrDefault();
        if (last != null &&
            (string.Equals(last.Stage, "searching_kb", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(last.Stage, "writing_reply", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(last.Stage, "preparing", StringComparison.OrdinalIgnoreCase)))
        {
            return GetProgressLabel(last);
        }

        return VisibleProgressSteps.Count > 0
            ? L["Messenger:AiProgressWorking"].Value
            : L["Messenger:AiThinking"].Value;
    }

    protected virtual bool IsProgressStarted(ChatAssistantProgressStep step) =>
        string.Equals(step.Status, "started", StringComparison.OrdinalIgnoreCase);

    protected virtual bool IsProgressSucceeded(ChatAssistantProgressStep step) =>
        string.Equals(step.Status, "succeeded", StringComparison.OrdinalIgnoreCase);

    protected virtual bool IsProgressFailed(ChatAssistantProgressStep step) =>
        string.Equals(step.Status, "failed", StringComparison.OrdinalIgnoreCase);

    protected virtual string GetProgressStageIcon(ChatAssistantProgressStep step) =>
        step.Stage switch
        {
            "searching_web" => "search",
            "searching_kb" => "search",
            "calling_tool" or "tool_result" => "sparkles",
            "writing_reply" => "message-circle",
            _ => "sparkles"
        };

    protected virtual string GetProgressStepClass(ChatAssistantProgressStep step)
    {
        var status = string.IsNullOrWhiteSpace(step.Status) ? "started" : step.Status.ToLowerInvariant();
        var stage = string.IsNullOrWhiteSpace(step.Stage) ? "preparing" : step.Stage.ToLowerInvariant();
        return $"chat-message-timeline__progress-step chat-message-timeline__progress-step--{status} chat-message-timeline__progress-step--{stage}";
    }

    protected virtual string GetProgressStatusLabel(ChatAssistantProgressStep step)
    {
        if (IsProgressSucceeded(step))
        {
            return L["Messenger:AiProgressStatusSucceeded"].Value;
        }

        if (IsProgressFailed(step))
        {
            return L["Messenger:AiProgressStatusFailed"].Value;
        }

        return L["Messenger:AiProgressStatusStarted"].Value;
    }

    protected virtual string GetProgressLabel(ChatAssistantProgressStep step)
    {
        if (!string.IsNullOrWhiteSpace(step.ToolName) &&
            (string.Equals(step.Stage, "calling_tool", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(step.Stage, "tool_result", StringComparison.OrdinalIgnoreCase)))
        {
            var activity = GetToolActivityLabel(step.ToolName);
            if (IsProgressFailed(step))
            {
                return L["Messenger:AiProgressActivityFailed", activity].Value;
            }

            return activity;
        }

        var hasRetrievedChunkCount = int.TryParse(step.Detail, NumberStyles.Integer,
            CultureInfo.InvariantCulture, out var retrievedChunkCount);

        return step.Stage switch
        {
            "preparing" when IsProgressSucceeded(step) => L["Messenger:AiProgressPrepared"].Value,
            "preparing" => L["Messenger:AiProgressPreparing"].Value,
            "searching_web" when IsProgressFailed(step) => L["Messenger:AiProgressWebFailed"].Value,
            "searching_web" when IsProgressSucceeded(step) => L["Messenger:AiProgressWebDone"].Value,
            "searching_web" => L["Messenger:AiProgressSearchingWeb"].Value,
            "searching_kb" when IsProgressFailed(step) => L["Messenger:AiProgressKbFailed"].Value,
            "searching_kb" when IsProgressSucceeded(step) && hasRetrievedChunkCount && retrievedChunkCount == 0
                => L["Messenger:AiProgressKbEmpty"].Value,
            "searching_kb" when IsProgressSucceeded(step)
                => hasRetrievedChunkCount && retrievedChunkCount > 0
                    ? L["Messenger:AiProgressKbDoneWithCount", retrievedChunkCount].Value
                    : L["Messenger:AiProgressKbDone"].Value,
            "searching_kb" => L["Messenger:AiProgressSearchingKb"].Value,
            "writing_reply" when IsProgressSucceeded(step) => L["Messenger:AiProgressReplyReady"].Value,
            "writing_reply" => L["Messenger:AiProgressWritingReply"].Value,
            _ => L["Messenger:AiThinking"].Value
        };
    }

    /// <summary>
    /// End-user activity copy for an MCP tool. Never shows protocol names.
    /// </summary>
    protected virtual string GetToolActivityLabel(string? toolName)
    {
        if (string.IsNullOrWhiteSpace(toolName))
        {
            return L["Messenger:AiProgressLookingUp"].Value;
        }

        var key = "Messenger:AiActivity:" + toolName.Trim();
        var localized = L[key];
        if (!localized.ResourceNotFound &&
            !string.Equals(localized.Value, key, StringComparison.Ordinal))
        {
            return localized.Value;
        }

        return L["Messenger:AiProgressLookingUp"].Value;
    }

    protected IReadOnlyList<ChatAssistantProgressStep> GetProgressSnapshot()
    {
        try
        {
            _progressSnapshot = AiProgressSteps.ToArray();
        }
        catch (InvalidOperationException)
        {
            // SignalR can update the backing list during a render. Keep the
            // last coherent snapshot instead of allowing the renderer to fail.
        }

        return _progressSnapshot;
    }

}
