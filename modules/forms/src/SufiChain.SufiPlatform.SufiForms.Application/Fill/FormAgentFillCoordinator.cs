using System.Globalization;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiForms.Fill;

/// <summary>
/// Fills one published form in a chat turn. Validation stays on the server.
/// The session lives in the distributed cache until submit or cancel removes it.
/// The created record, keyed by external reference, is the durable copy.
/// </summary>
public class FormAgentFillCoordinator : ITransientDependency
{
    public const string SourceModule = "SufiForms.AgentFill";

    private readonly IFormAgentFillAccess _access;
    private readonly IFormFillSessionStore _sessions;
    private readonly IFormFillDefinitionReader _definitions;
    private readonly IFormFillSubmissionLookup _submissions;
    private readonly IFormRecordAppService _records;
    private readonly FormRecordValuesValidator _validator;
    private readonly IFormFillApprovalGate _approval;
    private readonly IGuidGenerator _guids;

    public FormAgentFillCoordinator(
        IFormAgentFillAccess access,
        IFormFillSessionStore sessions,
        IFormFillDefinitionReader definitions,
        IFormFillSubmissionLookup submissions,
        IFormRecordAppService records,
        FormRecordValuesValidator validator,
        IFormFillApprovalGate approval,
        IGuidGenerator guids)
    {
        _access = access;
        _sessions = sessions;
        _definitions = definitions;
        _submissions = submissions;
        _records = records;
        _validator = validator;
        _approval = approval;
        _guids = guids;
    }

    public virtual async Task<FormFillToolResultDto> AskUserAsync(
        Guid? tenantId,
        string? formKey,
        Guid sessionId,
        string? question,
        IReadOnlyList<string>? quickReplies,
        bool allowCustomAnswer,
        string? fieldName,
        CancellationToken cancellationToken = default)
    {
        await _access.EnsureAsync(SufiFormsPermissions.Records.Create);
        var session = await OpenAsync(tenantId, formKey, sessionId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(fieldName) && session.Status != FormFillStatus.Submitted)
        {
            var definition = await _definitions.GetPublishedAsync(session.FormKey, cancellationToken);
            if (definition.FindField(fieldName) == null)
            {
                return Result(session, accepted: false, SufiFormsErrorCodes.AgentFillFieldUnknown);
            }
        }

        session.PendingQuestion = question?.Trim();
        session.PendingFieldName = string.IsNullOrWhiteSpace(fieldName) ? null : fieldName.Trim();
        session.PendingAllowsCustom = allowCustomAnswer;
        session.PendingReplies = (quickReplies ?? Array.Empty<string>())
            .Where(reply => !string.IsNullOrWhiteSpace(reply))
            .Select(reply => reply.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(reply => new FormQuickReplyDto { Value = reply, Label = reply })
            .ToList();
        session.Status = FormFillStatus.AwaitingUserInput;
        await _sessions.SaveAsync(session, cancellationToken);
        return Result(session, accepted: true);
    }

    public virtual async Task<FormFillToolResultDto> AnswerAsync(
        Guid? tenantId,
        Guid sessionId,
        string? answer,
        CancellationToken cancellationToken = default)
    {
        await _access.EnsureAsync(SufiFormsPermissions.Records.Create);
        var session = await RequireAsync(tenantId, sessionId, cancellationToken);
        if (session.Status != FormFillStatus.AwaitingUserInput)
        {
            return Result(session, accepted: false, SufiFormsErrorCodes.AgentFillNotWaiting);
        }

        var text = answer?.Trim() ?? string.Empty;
        if (!AcceptsAnswer(session, text))
        {
            return Result(session, accepted: false, SufiFormsErrorCodes.AgentFillAnswerRejected);
        }

        if (!string.IsNullOrWhiteSpace(session.PendingFieldName))
        {
            var definition = await _definitions.GetPublishedAsync(session.FormKey, cancellationToken);
            var field = definition.FindField(session.PendingFieldName);
            if (field == null)
            {
                return Result(session, accepted: false, SufiFormsErrorCodes.AgentFillFieldUnknown);
            }

            if (!_validator.TryValidateField(field, Coerce(field, text), out var errorCode))
            {
                session.Invalid[field.Name] = errorCode ?? SufiFormsErrorCodes.FormRecordFieldTypeMismatch;
                await _sessions.SaveAsync(session, cancellationToken);
                return Result(session, accepted: false, errorCode);
            }

            session.Values[field.Name] = text;
            session.Invalid.Remove(field.Name);
        }

        ClearPending(session);
        session.Status = FormFillStatus.Filling;
        await _sessions.SaveAsync(session, cancellationToken);
        return Result(session, accepted: true);
    }

    public virtual async Task<FormFillToolResultDto> FillFieldAsync(
        Guid? tenantId,
        Guid sessionId,
        string? fieldName,
        string? value,
        CancellationToken cancellationToken = default)
    {
        await _access.EnsureAsync(SufiFormsPermissions.Records.Create);
        var session = await RequireAsync(tenantId, sessionId, cancellationToken);
        if (session.Status == FormFillStatus.AwaitingUserInput)
        {
            return Result(session, accepted: false, SufiFormsErrorCodes.AgentFillAwaitingUser);
        }

        if (session.Status is FormFillStatus.Submitted or FormFillStatus.PausedForApproval)
        {
            return Result(session, accepted: false, SufiFormsErrorCodes.AgentFillNotWaiting);
        }

        var definition = await _definitions.GetPublishedAsync(session.FormKey, cancellationToken);
        var field = string.IsNullOrWhiteSpace(fieldName) ? null : definition.FindField(fieldName);
        if (field == null)
        {
            return Result(session, accepted: false, SufiFormsErrorCodes.AgentFillFieldUnknown);
        }

        var text = value?.Trim();
        if (!_validator.TryValidateField(field, Coerce(field, text), out var errorCode))
        {
            session.Invalid[field.Name] = errorCode ?? SufiFormsErrorCodes.FormRecordFieldTypeMismatch;
            await _sessions.SaveAsync(session, cancellationToken);
            return Result(session, accepted: false, errorCode);
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            session.Values.Remove(field.Name);
        }
        else
        {
            session.Values[field.Name] = text;
        }

        session.Invalid.Remove(field.Name);
        await _sessions.SaveAsync(session, cancellationToken);
        return Result(session, accepted: true);
    }

    public virtual async Task<FormFillStateDto> GetFillStateAsync(
        Guid? tenantId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        await _access.EnsureAsync(SufiFormsPermissions.Records.Default);
        var session = await RequireAsync(tenantId, sessionId, cancellationToken);
        var definition = await _definitions.GetPublishedAsync(session.FormKey, cancellationToken);
        var path = FormFillPath.Walk(definition.Fields, session.Values);
        var filled = new List<string>();
        var missing = new List<string>();
        foreach (var name in path)
        {
            var field = definition.FindField(name);
            var hasValue = session.Values.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value);
            if (hasValue)
            {
                filled.Add(name);
            }
            else if (field?.IsRequired == true)
            {
                missing.Add(name);
            }
        }

        return new FormFillStateDto
        {
            SessionId = session.Id,
            FormKey = session.FormKey,
            Status = session.Status,
            Filled = filled,
            Missing = missing,
            Invalid = session.Invalid.Keys.ToList(),
            BranchPath = path.ToList()
        };
    }

    public virtual async Task<FormFillToolResultDto> SubmitAsync(
        Guid? tenantId,
        Guid sessionId,
        string? idempotencyKey,
        bool approved,
        CancellationToken cancellationToken = default)
    {
        await _access.EnsureAsync(SufiFormsPermissions.Records.Create);
        var session = await RequireAsync(tenantId, sessionId, cancellationToken);
        if (session.Status == FormFillStatus.AwaitingUserInput)
        {
            return Result(session, accepted: false, SufiFormsErrorCodes.AgentFillAwaitingUser);
        }

        if (string.IsNullOrWhiteSpace(session.IdempotencyKey))
        {
            session.IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey)
                ? "form-fill:" + session.Id.ToString("N")
                : idempotencyKey.Trim();
            await _sessions.SaveAsync(session, cancellationToken);
        }

        if (session.SubmissionId is Guid existingId)
        {
            session.Status = FormFillStatus.Submitted;
            var existingResult = Result(session, accepted: true);
            existingResult.SubmissionId = existingId;
            existingResult.CreatedSubmission = false;
            await _sessions.RemoveAsync(session.TenantId, session.Id, cancellationToken);
            return existingResult;
        }

        var already = await _submissions.FindByExternalReferenceAsync(session.FormKey, session.IdempotencyKey, cancellationToken);
        if (already != null)
        {
            session.SubmissionId = already.Id;
            session.Status = FormFillStatus.Submitted;
            var found = Result(session, accepted: true);
            found.CreatedSubmission = false;
            await _sessions.RemoveAsync(session.TenantId, session.Id, cancellationToken);
            return found;
        }

        if (await _approval.PauseSubmitAsync(approved, cancellationToken))
        {
            session.Status = FormFillStatus.PausedForApproval;
            await _sessions.SaveAsync(session, cancellationToken);
            return Result(session, accepted: false, SufiFormsErrorCodes.AgentFillPausedForApproval);
        }

        var definition = await _definitions.GetPublishedAsync(session.FormKey, cancellationToken);
        var values = CoerceValues(definition, session);
        try
        {
            _validator.Validate(definition, values);
        }
        catch (BusinessException exception)
        {
            return Result(session, accepted: false, exception.Code);
        }

        try
        {
            var created = await _records.CreateAsync(session.FormKey, new CreateUpdateFormRecordDto
            {
                Values = values,
                SourceModule = SourceModule,
                ExternalReference = session.IdempotencyKey
            });
            session.SubmissionId = created.Id;
            session.Status = FormFillStatus.Submitted;
            var result = Result(session, accepted: true);
            result.CreatedSubmission = true;
            await _sessions.RemoveAsync(session.TenantId, session.Id, cancellationToken);
            return result;
        }
        catch (BusinessException exception)
        {
            return Result(session, accepted: false, exception.Code);
        }
    }

    public virtual async Task<FormFillToolResultDto> CancelAsync(
        Guid? tenantId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        await _access.EnsureAsync(SufiFormsPermissions.Records.Create);
        var session = await RequireAsync(tenantId, sessionId, cancellationToken);
        var result = Result(session, accepted: true);
        await _sessions.RemoveAsync(session.TenantId, session.Id, cancellationToken);
        return result;
    }

    private async Task<FormFillSession> OpenAsync(
        Guid? tenantId,
        string? formKey,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        if (sessionId != Guid.Empty)
        {
            return await RequireAsync(tenantId, sessionId, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(formKey))
        {
            throw new BusinessException(SufiFormsErrorCodes.AgentFillSessionNotFound);
        }

        var definition = await _definitions.GetPublishedAsync(formKey, cancellationToken);
        var session = new FormFillSession
        {
            Id = _guids.Create(),
            TenantId = tenantId,
            FormKey = definition.Key,
            Status = FormFillStatus.Filling
        };
        await _sessions.SaveAsync(session, cancellationToken);
        return session;
    }

    private async Task<FormFillSession> RequireAsync(Guid? tenantId, Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await _sessions.FindAsync(tenantId, sessionId, cancellationToken);
        if (session == null || session.TenantId != tenantId)
        {
            throw new BusinessException(SufiFormsErrorCodes.AgentFillSessionNotFound);
        }

        return session;
    }

    private static bool AcceptsAnswer(FormFillSession session, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var matched = session.PendingReplies.Any(reply =>
            string.Equals(reply.Value, text, StringComparison.OrdinalIgnoreCase));
        if (matched)
        {
            return true;
        }

        return session.PendingAllowsCustom;
    }

    private static void ClearPending(FormFillSession session)
    {
        session.PendingQuestion = null;
        session.PendingFieldName = null;
        session.PendingAllowsCustom = false;
        session.PendingReplies = new List<FormQuickReplyDto>();
    }

    private static Dictionary<string, object?> CoerceValues(FormDefinition definition, FormFillSession session)
    {
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in definition.Fields)
        {
            if (!session.Values.TryGetValue(field.Name, out var text) || string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            values[field.Name] = Coerce(field, text);
        }

        return values;
    }

    private static object? Coerce(FormField field, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (field.FieldType is FormFieldType.Integer or FormFieldType.Year &&
            long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
        {
            return integer;
        }

        if (field.FieldType is FormFieldType.Boolean or FormFieldType.Checkbox or FormFieldType.Switch or FormFieldType.Consent &&
            bool.TryParse(text, out var flag))
        {
            return flag;
        }

        return text;
    }

    private static FormFillToolResultDto Result(FormFillSession session, bool accepted, string? errorCode = null)
    {
        return new FormFillToolResultDto
        {
            SessionId = session.Id,
            Status = session.Status,
            Accepted = accepted,
            ErrorCode = errorCode,
            Question = session.PendingQuestion,
            QuickReplies = session.PendingReplies.ToList(),
            AllowCustomAnswer = session.PendingAllowsCustom,
            SubmissionId = session.SubmissionId
        };
    }
}
