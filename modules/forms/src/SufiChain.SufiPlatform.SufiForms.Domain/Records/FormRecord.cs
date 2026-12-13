using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Aggregate root representing a single submitted response for a form definition.
/// <c>Values</c> is the raw field payload serialized as JSON.
/// Typed meta columns allow integration lookups without touching Values.
/// </summary>
public class FormRecord : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid FormDefinitionId { get; protected set; }

    /// <summary>Denormalized form key for queries that do not need to join FormDefinition.</summary>
    public virtual string FormKey { get; protected set; } = null!;

    /// <summary>Schema version of the <c>FormDefinition</c> at the time this record was written.</summary>
    public virtual int SchemaVersion { get; protected set; }

    /// <summary>Field values serialized as JSON (key = FormField.Name, value = typed payload).</summary>
    public virtual string ValuesJson { get; protected set; } = "{}";

    // ── Typed meta (not ExtraProperties) ────────────────────────

    /// <summary>Module that created this record (e.g. <c>SufiCMS</c>), if any.</summary>
    public virtual string? SourceModule { get; protected set; }

    /// <summary>External id in the owning module's own data store.</summary>
    public virtual string? ExternalReference { get; protected set; }

    /// <summary>Workflow instance that owns this record, if the record was created by a workflow.</summary>
    public virtual Guid? WorkflowInstanceId { get; protected set; }

    /// <summary>
    /// Chat session (conversation) this submission was filled from.
    /// Null for a submission that was not filled inside a chat. No foreign key: Chat owns that row.
    /// </summary>
    public virtual Guid? ChatSessionId { get; protected set; }

    protected FormRecord() { }

    internal FormRecord(
        Guid id,
        Guid? tenantId,
        Guid formDefinitionId,
        string formKey,
        int schemaVersion,
        string valuesJson)
    {
        Id = id;
        TenantId = tenantId;
        FormDefinitionId = formDefinitionId;
        FormKey = formKey;
        SchemaVersion = schemaVersion;
        ValuesJson = valuesJson;
    }

    public virtual FormRecord SetValues(string valuesJson)
    {
        ValuesJson = valuesJson ?? "{}";
        return this;
    }

    public virtual FormRecord SetSourceModule(string? module)
    {
        SourceModule = module;
        return this;
    }

    public virtual FormRecord SetExternalReference(string? reference)
    {
        ExternalReference = reference;
        return this;
    }

    public virtual FormRecord SetWorkflowInstanceId(Guid? instanceId)
    {
        WorkflowInstanceId = instanceId;
        return this;
    }

    public virtual FormRecord SetChatSessionId(Guid? chatSessionId)
    {
        ChatSessionId = chatSessionId is null || chatSessionId == Guid.Empty
            ? null
            : chatSessionId;
        return this;
    }
}
