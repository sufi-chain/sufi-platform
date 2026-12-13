using SufiChain.SufiPlatform.SufiForms.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiForms.Jobs;

/// <summary>
/// Aggregate root tracking an import or export background job for a form.
/// <c>RequestedByUserId</c> is set by the application layer — not from <c>ICurrentUser</c> in the domain.
/// </summary>
public class FormDataJob : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual FormDataJobType JobType { get; protected set; }

    public virtual Guid FormDefinitionId { get; protected set; }

    /// <summary>Denormalized form key.</summary>
    public virtual string FormKey { get; protected set; } = null!;

    public virtual FormDataJobStatus Status { get; protected set; } = FormDataJobStatus.Pending;

    /// <summary>Set by the application layer from <c>CurrentUser.Id</c>.</summary>
    public virtual Guid RequestedByUserId { get; protected set; }

    /// <summary>Serialized <c>FormQueryInput</c> snapshot for export jobs.</summary>
    public virtual string? FilterSnapshot { get; protected set; }

    /// <summary>FileManager item id of the uploaded CSV for import jobs.</summary>
    public virtual Guid? SourceFileItemId { get; protected set; }

    /// <summary>FileManager item id of the generated result file (export or error report).</summary>
    public virtual Guid? ResultFileItemId { get; protected set; }

    public virtual string? ErrorSummary { get; protected set; }

    public virtual int ProcessedCount { get; protected set; }
    public virtual int SuccessCount { get; protected set; }
    public virtual int FailureCount { get; protected set; }

    public virtual DateTime? StartedAt { get; protected set; }
    public virtual DateTime? CompletedAt { get; protected set; }

    protected FormDataJob() { }

    public FormDataJob(
        Guid id,
        Guid? tenantId,
        FormDataJobType jobType,
        Guid formDefinitionId,
        string formKey,
        Guid requestedByUserId)
    {
        Id = id;
        TenantId = tenantId;
        JobType = jobType;
        FormDefinitionId = formDefinitionId;
        FormKey = formKey;
        RequestedByUserId = requestedByUserId;
        Status = FormDataJobStatus.Pending;
    }

    public virtual FormDataJob SetFilterSnapshot(string? snapshot)
    {
        FilterSnapshot = snapshot;
        return this;
    }

    public virtual FormDataJob SetSourceFileItemId(Guid? fileItemId)
    {
        SourceFileItemId = fileItemId;
        return this;
    }

    public virtual FormDataJob Start(DateTime startedAt)
    {
        if (Status != FormDataJobStatus.Pending)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDataJobAlreadyRunning)
                .WithData("jobId", Id);
        }

        Status = FormDataJobStatus.Running;
        StartedAt = startedAt;
        return this;
    }

    public virtual FormDataJob SetErrorSummary(string? summary)
    {
        ErrorSummary = summary;
        return this;
    }

    public virtual FormDataJob Complete(DateTime completedAt, int processed, int succeeded, int failed, Guid? resultFileItemId)
    {
        Status = FormDataJobStatus.Succeeded;
        CompletedAt = completedAt;
        ProcessedCount = processed;
        SuccessCount = succeeded;
        FailureCount = failed;
        ResultFileItemId = resultFileItemId;
        return this;
    }

    public virtual FormDataJob Fail(DateTime completedAt, string? errorSummary, int processed, int succeeded, int failed, Guid? errorFileItemId)
    {
        Status = FormDataJobStatus.Failed;
        CompletedAt = completedAt;
        ErrorSummary = errorSummary;
        ProcessedCount = processed;
        SuccessCount = succeeded;
        FailureCount = failed;
        ResultFileItemId = errorFileItemId;
        return this;
    }

    public virtual FormDataJob Cancel()
    {
        if (Status != FormDataJobStatus.Pending)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDataJobCannotCancel)
                .WithData("jobId", Id);
        }

        Status = FormDataJobStatus.Cancelled;
        return this;
    }
}
