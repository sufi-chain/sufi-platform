using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Fill;
using SufiChain.SufiPlatform.SufiForms.Permissions;

namespace SufiChain.SufiPlatform.SufiForms.Mcp;

/// <summary>
/// Chat tools that fill a published form one field at a time.
/// <see cref="SubmitFormAsync"/> cannot approve itself. Approval uses <see cref="SubmitApprovedFormAsync"/>.
/// </summary>
[Authorize]
public class FormAgentFillAppService : SufiApplicationService
{
    protected FormAgentFillCoordinator Coordinator { get; }

    public FormAgentFillAppService(FormAgentFillCoordinator coordinator)
    {
        Coordinator = coordinator;
        LocalizationResource = typeof(Localization.SufiFormsResource);
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.AskUser,
        "Asks the user one question and pauses the turn until they answer. "
        + "Quick replies are optional. A custom answer is allowed only when allowCustomAnswer is true.",
        Effect = AgentActionEffect.Write,
        RequiresPermission = true,
        PermissionName = SufiFormsPermissions.Records.Create)]
    [Authorize(SufiFormsPermissions.Records.Create)]
    public virtual Task<FormFillToolResultDto> AskUserAsync(
        string formKey,
        Guid sessionId,
        string question,
        List<string>? quickReplies,
        bool allowCustomAnswer,
        string? fieldName)
    {
        return Coordinator.AskUserAsync(
            CurrentTenant.Id,
            formKey,
            sessionId,
            question,
            quickReplies,
            allowCustomAnswer,
            fieldName);
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.FillField,
        "Sets one field on the current fill session. The value is checked on the server against the published form. "
        + "An invalid value is not stored.",
        Effect = AgentActionEffect.Write,
        RequiresPermission = true,
        PermissionName = SufiFormsPermissions.Records.Create)]
    [Authorize(SufiFormsPermissions.Records.Create)]
    public virtual Task<FormFillToolResultDto> FillFieldAsync(Guid sessionId, string fieldName, string? value)
    {
        return Coordinator.FillFieldAsync(CurrentTenant.Id, sessionId, fieldName, value);
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.GetFillState,
        "Returns the filled, missing, and invalid fields, and the current branch path.",
        ReadOnly = true,
        Effect = AgentActionEffect.Read,
        RequiresPermission = true,
        PermissionName = SufiFormsPermissions.Records.Default)]
    [Authorize(SufiFormsPermissions.Records.Default)]
    public virtual Task<FormFillStateDto> GetFillStateAsync(Guid sessionId)
    {
        return Coordinator.GetFillStateAsync(CurrentTenant.Id, sessionId);
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.SubmitForm,
        "Submits the fill session through the normal form record path. "
        + "One idempotency key creates one record. If the tool is on the approval list, the submit pauses.",
        Effect = AgentActionEffect.Write,
        RequiresPermission = true,
        PermissionName = SufiFormsPermissions.Records.Create)]
    [Authorize(SufiFormsPermissions.Records.Create)]
    public virtual Task<FormFillToolResultDto> SubmitFormAsync(Guid sessionId, string? idempotencyKey)
    {
        return Coordinator.SubmitAsync(CurrentTenant.Id, sessionId, idempotencyKey, approved: false);
    }

    public virtual Task<FormFillToolResultDto> SubmitApprovedFormAsync(Guid sessionId, string? idempotencyKey)
    {
        return Coordinator.SubmitAsync(CurrentTenant.Id, sessionId, idempotencyKey, approved: true);
    }

    public virtual Task<FormFillToolResultDto> AnswerAsync(Guid sessionId, string? answer)
    {
        return Coordinator.AnswerAsync(CurrentTenant.Id, sessionId, answer);
    }

    public virtual Task<FormFillToolResultDto> CancelAsync(Guid sessionId)
    {
        return Coordinator.CancelAsync(CurrentTenant.Id, sessionId);
    }
}
