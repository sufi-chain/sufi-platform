using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Guids;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Durable pause and resume for a non-CMS tool call on a live agent run.
/// CMS publish stays on the pending-action sink.
/// </summary>
public static class LiveAgentRunResume
{
    public const string WorkerId = "live-runtime";

    public const string PendingToolArtifact = "pending-tool";

    public const string ApprovalClaimedArtifact = "approval-claimed";

    public const string RunIdMetadataKey = "SufiAI.AgentRunId";

    public const string ApprovalGrantedMetadataKey = "SufiAI.AgentApprovalGranted";

    public const string RequestMemoryKey = "request";

    public const string ReplyMemoryKey = "reply";

    public const string ToolResultMemoryKey = "toolResult";

    public static AgentRun Open(
        Guid id,
        Guid? tenantId,
        Guid? userId,
        string request,
        string agentKey,
        IGuidGenerator guidGenerator,
        string idempotencyKey)
    {
        var key = string.IsNullOrWhiteSpace(agentKey) ? ProductAgentKeys.Chat : agentKey.Trim();
        if (key.Length > AgentFoundationsConsts.MaxAgentKeyLength)
        {
            key = key[..AgentFoundationsConsts.MaxAgentKeyLength];
        }

        return new AgentRun(
            id,
            tenantId,
            userId,
            string.IsNullOrWhiteSpace(request) ? "-" : request.Trim(),
            key,
            stepCount: 2,
            maxRetries: 0,
            guidGenerator,
            idempotencyKey,
            new[] { AgentRunStepKind.LlmCall, AgentRunStepKind.ToolCall });
    }

    public static bool TrySuspend(AgentRun run, string toolName, string payload, DateTime now, IGuidGenerator guidGenerator)
    {
        if (run.Status != AgentRunStatus.Running || McpToolClassification.IsPublishClass(toolName))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(payload) || payload.Length > AgentFoundationsConsts.MaxArtifactContentLength)
        {
            return false;
        }

        var token = run.AcquireLease(WorkerId);
        if (!run.CompleteStep(1, Fit("paused:" + toolName), WorkerId, token, now, guidGenerator))
        {
            return false;
        }

        run.AddArtifact(guidGenerator.Create(), PendingToolArtifact, payload);
        run.SuspendForApproval(toolName, "t:" + run.Id.ToString("N"), now, guidGenerator);
        return run.Status == AgentRunStatus.Suspended;
    }

    public static string? Approve(AgentRun run, DateTime now, IGuidGenerator guidGenerator)
    {
        run.ApprovePending(now, guidGenerator);
        return run.Artifacts.LastOrDefault(item => item.Name == PendingToolArtifact)?.Content;
    }

    /// <summary>
    /// Approves and persists the "executing" state before the tool runs, so a parallel decision
    /// sees the run is no longer suspended and cannot execute the same tool twice.
    /// </summary>
    public static string? ClaimApproval(AgentRun run, DateTime now, IGuidGenerator guidGenerator)
    {
        if (run.Artifacts.Any(item => item.Name == ApprovalClaimedArtifact))
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentRunNotSuspended);
        }

        if (run.Status == AgentRunStatus.Suspended)
        {
            run.ApprovePending(now, guidGenerator);
        }
        else if (run.Status != AgentRunStatus.Running || !run.PendingApprovalGranted)
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentRunNotSuspended);
        }

        run.AddArtifact(guidGenerator.Create(), ApprovalClaimedArtifact, "t:" + run.Id.ToString("N"));
        return run.Artifacts.LastOrDefault(item => item.Name == PendingToolArtifact)?.Content;
    }

    public static void Reject(AgentRun run, DateTime now, IGuidGenerator guidGenerator)
    {
        run.RejectPending(now, guidGenerator);
    }

    public static string CompleteApproved(AgentRun run, string? toolResult, DateTime now, IGuidGenerator guidGenerator)
    {
        var token = run.AcquireLease(WorkerId);
        var once = run.TryApplyApprovedSideEffect(guidGenerator.Create(), () => Fit(toolResult));
        foreach (var step in run.Steps.Where(item => item.Status == AgentRunStepStatus.Pending).OrderBy(item => item.Sequence))
        {
            if (!run.CompleteStep(step.Sequence, once ?? string.Empty, WorkerId, token, now, guidGenerator))
            {
                throw new BusinessException(AIHooshvareErrorCodes.AgentRunNotSuspended);
            }
        }

        return once ?? string.Empty;
    }

    public static bool TryFinish(AgentRun run, string? reply, DateTime now, IGuidGenerator guidGenerator)
    {
        if (run.Status != AgentRunStatus.Running)
        {
            return false;
        }

        var token = run.AcquireLease(WorkerId);
        var text = Fit(reply);
        foreach (var step in run.Steps.Where(item => item.Status == AgentRunStepStatus.Pending).OrderBy(item => item.Sequence).ToList())
        {
            var result = step.Sequence == 1 ? text : "no paused tool";
            if (!run.CompleteStep(step.Sequence, result, WorkerId, token, now, guidGenerator))
            {
                return false;
            }
        }

        return run.Status == AgentRunStatus.Completed;
    }

    public static void Abandon(AgentRun run)
    {
        if (run.Status == AgentRunStatus.Running)
        {
            run.ApplyCommand(AgentRunCommand.Cancel, WorkerId, null);
        }
    }

    public static string? BuildPayload(string toolName, string workspaceName, string? accessLevel, string? sessionId, string parametersJson)
    {
        var payload = JsonSerializer.Serialize(new PendingToolPayload
        {
            ToolName = toolName,
            WorkspaceName = workspaceName,
            AccessLevel = accessLevel,
            SessionId = sessionId,
            ParametersJson = parametersJson
        });
        return payload.Length > AgentFoundationsConsts.MaxArtifactContentLength ? null : payload;
    }

    public static PendingToolPayload? ReadPayload(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PendingToolPayload>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Fit(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= AgentFoundationsConsts.MaxStepResultLength
            ? value
            : value[..AgentFoundationsConsts.MaxStepResultLength];
    }

    public sealed class PendingToolPayload
    {
        public string ToolName { get; set; } = string.Empty;

        public string WorkspaceName { get; set; } = string.Empty;

        public string? AccessLevel { get; set; }

        public string? SessionId { get; set; }

        public string ParametersJson { get; set; } = "{}";
    }
}
