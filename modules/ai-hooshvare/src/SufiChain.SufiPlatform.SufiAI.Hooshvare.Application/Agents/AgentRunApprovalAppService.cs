using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using RequiresFeatureAttribute = SufiChain.SufiPlatform.Features.RequiresFeatureAttribute;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Claims;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// A reviewer with AI Hooshvare Edit accepts or rejects a non-CMS tool paused on a live run.
/// Approval runs the tool once. Rejection does not run it. The tenant filter stays on the run.
/// </summary>
[Authorize(AIHooshvarePermissions.Edit)]
[RequiresFeature(SufiAiHooshvaresFeatures.Enable, SufiAiHooshvaresFeatures.Agents, RequiresAll = true)]
public class AgentRunApprovalAppService : SufiApplicationService, IAgentRunApprovalAppService
{
    private readonly IRepository<AgentRun, Guid> _runs;
    private readonly IMCPToolRegistry _tools;
    private readonly IMCPToolExecutor _executor;
    private readonly AgentMemoryWriter _writer;
    private readonly IChatAgentTurnEntitlement _entitlement;

    public AgentRunApprovalAppService(
        IRepository<AgentRun, Guid> runs,
        IMCPToolRegistry tools,
        IMCPToolExecutor executor,
        AgentMemoryWriter writer,
        IChatAgentTurnEntitlement entitlement)
    {
        _runs = runs;
        _tools = tools;
        _executor = executor;
        _writer = writer;
        _entitlement = entitlement;
        LocalizationResource = typeof(AIHooshvareResource);
    }

    public virtual async Task<AgentRunDecisionDto> DecideAsync(DecideAgentRunInput input, CancellationToken cancellationToken = default)
    {
        await _entitlement.EnsureAgentInPlanAsync(cancellationToken);

        var run = await _runs.FindAsync(input.RunId, includeDetails: true, cancellationToken);
        if (run == null || !AgentMemoryCatalog.SameTenant(run.TenantId, CurrentTenant.Id))
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentRunNotSuspended);
        }

        if (run.Status != AgentRunStatus.Suspended)
        {
            return Map(run, toolExecuted: false);
        }

        if (!input.Approved)
        {
            LiveAgentRunResume.Reject(run, Clock.Now, GuidGenerator);
            await _runs.UpdateAsync(run, autoSave: true, cancellationToken);
            return Map(run, toolExecuted: false);
        }

        // Claim the run before executing so a parallel decision cannot execute the same tool twice.
        var payloadJson = LiveAgentRunResume.ClaimApproval(run, Clock.Now, GuidGenerator);
        await _runs.UpdateAsync(run, autoSave: true, cancellationToken);
        var payload = LiveAgentRunResume.ReadPayload(payloadJson);
        var sessionId = Guid.TryParse(payload?.SessionId, out var parsedSession) ? parsedSession : Guid.Empty;
        await _entitlement.EnsureQuotaAsync(sessionId, cancellationToken);

        var executed = false;
        string result;
        using (ChatAgentTurnRecording.SuppressInner())
        {
            if (payload == null || string.IsNullOrWhiteSpace(payload.ToolName) || string.IsNullOrWhiteSpace(payload.WorkspaceName))
            {
                result = L["Hooshvare:AgentApprovalMissingPayload"];
            }
            else
            {
                try
                {
                    result = await ExecuteOnceAsync(run, payload, cancellationToken);
                    executed = true;
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    Logger.LogWarning(exception, "Approved agent tool {Tool} failed for run {RunId}.", payload.ToolName, run.Id);
                    result = L["Hooshvare:AgentTurnFailed"];
                }
            }
        }

        var stored = LiveAgentRunResume.CompleteApproved(run, result, Clock.Now, GuidGenerator);
        await _runs.UpdateAsync(run, autoSave: true, cancellationToken);
        var subject = run.UserId is Guid userId
            ? AgentMemorySubject.User(userId)
            : AgentMemorySubject.ForTenant(run.TenantId);
        await _writer.SetRunMemoryAsync(CurrentTenant.Id, run.Id, subject, LiveAgentRunResume.ToolResultMemoryKey, stored, cancellationToken);
        await _entitlement.RecordCompletedTurnAsync(
            sessionId,
            inputTokens: null,
            outputTokens: null,
            totalTokens: null,
            providerName: null,
            payload?.WorkspaceName,
            cancellationToken);
        var decision = Map(run, executed);
        decision.Outcome = stored;
        return decision;
    }

    private async Task<string> ExecuteOnceAsync(AgentRun run, LiveAgentRunResume.PendingToolPayload payload, CancellationToken cancellationToken)
    {
        var resolution = await _tools.ResolveAsync(new[] { payload.ToolName }, cancellationToken);
        var tool = resolution.Tools.FirstOrDefault(item => string.Equals(item.Name, payload.ToolName, StringComparison.OrdinalIgnoreCase));
        if (tool == null)
        {
            return L["Hooshvare:AgentApprovalToolNotFound"];
        }

        var context = new WorkspaceContext
        {
            WorkspaceName = payload.WorkspaceName,
            TenantId = run.TenantId,
            UserId = run.UserId,
            CallContext = CallFor(run, payload),
            Metadata = new Dictionary<string, object?>
            {
                [LiveAgentRunResume.RunIdMetadataKey] = run.Id.ToString("D"),
                [LiveAgentRunResume.ApprovalGrantedMetadataKey] = "true"
            }
        };
        if (!string.IsNullOrWhiteSpace(payload.AccessLevel))
        {
            context.Metadata[AgentAccessPolicy.MetadataKey] = payload.AccessLevel;
        }

        var executed = await _executor.ExecuteAsync(tool, context, ReadParameters(payload.ParametersJson), cancellationToken);
        if (!executed.Success)
        {
            Logger.LogWarning("Approved agent tool {Tool} did not succeed for run {RunId}.", payload.ToolName, run.Id);
            return L["Hooshvare:AgentApprovalFailed"];
        }

        return executed.Result switch
        {
            null => string.Empty,
            string text => text,
            _ => JsonSerializer.Serialize(executed.Result)
        };
    }

    private static AgentCallContext CallFor(AgentRun run, LiveAgentRunResume.PendingToolPayload payload)
    {
        if (run.UserId is not Guid userId)
        {
            return AgentCallContext.Anonymous(run.TenantId, payload.SessionId);
        }

        var claims = new List<Claim> { new(AbpClaimTypes.UserId, userId.ToString()) };
        if (run.TenantId is Guid tenantId)
        {
            claims.Add(new Claim(AbpClaimTypes.TenantId, tenantId.ToString()));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "AgentRunResume"));
        var call = AgentCallContext.ForUser(run.TenantId, userId, principal, payload.SessionId);
        var scope = payload.AccessLevel switch
        {
            HooshvareAgentToolScopeValues.ReadOnly => AgentToolScope.ReadOnly,
            HooshvareAgentToolScopeValues.Full => AgentToolScope.Full,
            _ => (AgentToolScope?)null
        };
        return call.WithAgentScope(scope);
    }

    private static Dictionary<string, object?> ReadParameters(string? json)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return result;
        }

        foreach (var property in document.RootElement.EnumerateObject())
        {
            result[property.Name] = property.Value.Clone();
        }

        return result;
    }

    private static AgentRunDecisionDto Map(AgentRun run, bool toolExecuted)
    {
        return new AgentRunDecisionDto
        {
            RunId = run.Id,
            Status = run.Status,
            ToolExecuted = toolExecuted,
            Outcome = run.Outcome
        };
    }
}
