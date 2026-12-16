using System.Text.Json;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using SufiChain.SufiPlatform.SufiAI.MCP.Execution;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Enforces an explicit access level and the approval rule list. An agent with no level
/// (and an edition ceiling of Full) keeps the caller's own permissions.
/// </summary>
public class AgentApprovalMcpToolDecisionGate : IMcpToolDecisionGate, ITransientDependency
{
    private readonly AgentApprovalRuleProvider _rules;
    private readonly AgentTurnToolCallLog _turn;
    private readonly IAgentPublishApprovalSink _publishApprovals;
    private readonly LiveAgentRunCoordinator _runs;

    public AgentApprovalMcpToolDecisionGate(
        AgentApprovalRuleProvider rules,
        AgentTurnToolCallLog turn,
        IAgentPublishApprovalSink publishApprovals,
        LiveAgentRunCoordinator runs)
    {
        _rules = rules;
        _turn = turn;
        _publishApprovals = publishApprovals;
        _runs = runs;
    }

    public virtual async Task<string?> GetBlockReasonAsync(
        WorkspaceContext context,
        string toolName,
        IReadOnlyDictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        var level = ReadLevel(context);
        if (string.IsNullOrEmpty(level))
        {
            // No stored scope means inherit the caller's own permissions (Full). Tenant and
            // host-minimum approval rules must still be enforced. If a rule matches but there
            // is no run to pause, the call is blocked (safe default).
            level = "Full";
        }

        var tool = McpToolClassification.DescribeKnown(toolName);
        var decision = AgentToolGate.Evaluate(
            AgentAccessPolicy.ToAccess(level),
            tool,
            await _rules.GetEffectiveListAsync(),
            new HashSet<string>(StringComparer.Ordinal),
            _turn.Names,
            await _rules.GetMaxDistinctToolCallsAsync(),
            approved: ReadGranted(context) || HooshvareToolSession.WritesGrantedNow);

        if (decision.Kind == AgentToolDecisionKind.Allowed)
        {
            _turn.Add(toolName);
            return null;
        }

        if (decision.Kind == AgentToolDecisionKind.PausedForApproval)
        {
            HooshvareToolSession.NoteNeedsConfirmation(toolName);
        }

        if (decision.Kind == AgentToolDecisionKind.PausedForApproval && !tool.IsPublishClass)
        {
            var runId = ReadRunId(context);
            if (runId is Guid id
                && await _runs.TrySuspendAsync(
                    id,
                    toolName,
                    context.WorkspaceName,
                    level,
                    context.CallContext?.SessionId,
                    parameters,
                    cancellationToken))
            {
                return decision.Message + " runId=" + id.ToString("D");
            }

            // No run to pause (or pause failed): block rather than execute.
            return decision.Message;
        }

        if (decision.Kind == AgentToolDecisionKind.PausedForApproval && tool.IsPublishClass)
        {
            var pageId = ReadGuid(parameters, "pageId") ?? ReadGuid(parameters, "PageId") ?? Guid.Empty;
            if (context.CallContext?.UserId is Guid userId)
            {
                var pendingId = await _publishApprovals.RecordAsync(new AgentPublishApprovalRequest
                {
                    TenantId = context.CallContext.TenantId ?? context.TenantId,
                    UserId = userId,
                    SessionId = ReadSession(context),
                    PageId = pageId,
                    Culture = ReadString(parameters, "culture"),
                    ToolName = toolName
                }, cancellationToken);
                if (pendingId is Guid recorded)
                {
                    return decision.Message + " pendingActionId=" + recorded.ToString("D");
                }
            }
        }

        return decision.Message;
    }

    private static string? ReadLevel(WorkspaceContext context)
    {
        if (context.Metadata != null
            && context.Metadata.TryGetValue(AgentAccessPolicy.MetadataKey, out var value)
            && value is string level
            && !string.IsNullOrWhiteSpace(level))
        {
            return level;
        }

        return null;
    }

    private static bool ReadGranted(WorkspaceContext context)
    {
        if (context.Metadata == null
            || !context.Metadata.TryGetValue(LiveAgentRunResume.ApprovalGrantedMetadataKey, out var value)
            || value is null)
        {
            return false;
        }

        return value is bool granted
            ? granted
            : string.Equals(value.ToString(), "true", StringComparison.OrdinalIgnoreCase);
    }

    private static Guid? ReadRunId(WorkspaceContext context)
    {
        if (context.Metadata == null
            || !context.Metadata.TryGetValue(LiveAgentRunResume.RunIdMetadataKey, out var value))
        {
            return null;
        }

        return value switch
        {
            Guid guid => guid,
            string text when Guid.TryParse(text, out var parsed) => parsed,
            _ => null
        };
    }

    private static Guid? ReadSession(WorkspaceContext context)
    {
        return Guid.TryParse(context.CallContext?.SessionId, out var sessionId) ? sessionId : null;
    }

    internal static Guid? ReadGuid(IReadOnlyDictionary<string, object?> parameters, string key)
    {
        if (!parameters.TryGetValue(key, out var value) || value is null)
        {
            return null;
        }

        return value switch
        {
            Guid guid => guid,
            string text when Guid.TryParse(text, out var parsed) => parsed,
            JsonElement element when element.ValueKind == JsonValueKind.String && Guid.TryParse(element.GetString(), out var fromJson) => fromJson,
            _ => null
        };
    }

    private static string? ReadString(IReadOnlyDictionary<string, object?> parameters, string key)
    {
        if (!parameters.TryGetValue(key, out var value) || value is null)
        {
            return null;
        }

        return value switch
        {
            string text => text,
            JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString(),
            _ => value.ToString()
        };
    }
}
