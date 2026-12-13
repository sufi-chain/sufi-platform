using SufiChain.SufiPlatform.SufiForms.Enums;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Aggregate root representing a form schema (definition + field list).
/// A published definition is immutable for field-breaking changes;
/// minor additions keep the same <see cref="SchemaVersion"/>.
/// </summary>
public class FormDefinition : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    /// <summary>Stable code key unique within tenant, e.g. <c>ticket-intake</c>.</summary>
    public virtual string Key { get; protected set; } = null!;

    public virtual string Name { get; protected set; } = null!;
    public virtual string DisplayName { get; protected set; } = null!;
    public virtual string? Description { get; protected set; }

    /// <summary>Bumped on each breaking publish. Records retain their creation-time version.</summary>
    public virtual int SchemaVersion { get; protected set; } = 1;

    public virtual FormPublishState PublishState { get; protected set; } = FormPublishState.Draft;

    /// <summary>
    /// TagLink scope applied to records of this form.
    /// Defaults to <c>sufiforms</c>; may be overridden to <c>sufiforms:{formKey}</c> for form-specific tag namespaces.
    /// </summary>
    public virtual string TagScope { get; protected set; } = SufiFormsConsts.DefaultTagScope;

    public virtual bool IsActive { get; protected set; } = true;

    /// <summary>
    /// ExtraProperties key. Missing or false keeps the published form off the anonymous API.
    /// </summary>
    public const string AllowAnonymousPublicPropertyName = "AllowAnonymousPublic";

    /// <summary>
    /// Opt-in for anonymous read and submit. Stored in <see cref="ExtraProperties"/>, default off.
    /// </summary>
    public virtual bool AllowAnonymousPublic
    {
        get => this.GetProperty<bool>(AllowAnonymousPublicPropertyName);
        protected set => this.SetProperty(AllowAnonymousPublicPropertyName, value);
    }

    public virtual ICollection<FormField> Fields { get; protected set; } = new List<FormField>();

    /// <summary>Optional pages. Empty means the form is a single linear field list, as before.</summary>
    public virtual ICollection<FormPage> Pages { get; protected set; } = new List<FormPage>();

    protected FormDefinition() { }

    internal FormDefinition(Guid id, Guid? tenantId, string key, string name, string displayName)
    {
        Id = id;
        TenantId = tenantId;
        SetKey(key);
        SetName(name);
        SetDisplayName(displayName);
    }

    public virtual FormDefinition SetKey(string key)
    {
        Check.NotNullOrWhiteSpace(key, nameof(key), SufiFormsConsts.MaxKeyLength);
        Key = key.Trim().ToLowerInvariant();
        return this;
    }

    public virtual FormDefinition SetName(string name)
    {
        Check.NotNullOrWhiteSpace(name, nameof(name), SufiFormsConsts.MaxNameLength);
        Name = name;
        return this;
    }

    public virtual FormDefinition SetDisplayName(string displayName)
    {
        Check.NotNullOrWhiteSpace(displayName, nameof(displayName), SufiFormsConsts.MaxDisplayNameLength);
        DisplayName = displayName;
        return this;
    }

    public virtual FormDefinition SetDescription(string? description)
    {
        Description = description;
        return this;
    }

    public virtual FormDefinition SetTagScope(string? scope)
    {
        TagScope = !string.IsNullOrWhiteSpace(scope) ? scope : SufiFormsConsts.DefaultTagScope;
        return this;
    }

    public virtual FormDefinition SetActive(bool isActive)
    {
        IsActive = isActive;
        return this;
    }

    public virtual FormDefinition SetAllowAnonymousPublic(bool allow)
    {
        AllowAnonymousPublic = allow;
        return this;
    }

    // ── Field management ────────────────────────────────────────

    public virtual FormDefinition AddField(FormField field)
    {
        if (Fields.Any(f => string.Equals(f.Name, field.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionFieldNameConflict)
                .WithData("fieldName", field.Name);
        }

        field.AttachBranchRules(TenantId);
        Fields.Add(field);
        return this;
    }

    public virtual FormDefinition RemoveField(Guid fieldId)
    {
        var field = Fields.FirstOrDefault(f => f.Id == fieldId);
        if (field != null)
        {
            Fields.Remove(field);
        }

        return this;
    }

    public virtual FormField? FindField(string name) =>
        Fields.FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));

    public virtual FormDefinition AddPage(FormPage page)
    {
        if (Pages.Any(item => string.Equals(item.Key, page.Key, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionPageKeyConflict)
                .WithData("pageKey", page.Key);
        }

        page.Attach(Id, TenantId);
        Pages.Add(page);
        return this;
    }

    public virtual FormDefinition RemovePage(Guid pageId)
    {
        var page = Pages.FirstOrDefault(item => item.Id == pageId);
        if (page != null)
        {
            Pages.Remove(page);
        }

        return this;
    }

    public virtual FormPage? FindPage(string key) =>
        Pages.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Checks show/skip/next rules against the ChatBot branching core.
    /// A form with no rules and no pages is valid and keeps the linear field list.
    /// </summary>
    public virtual void ValidateBranchGraph()
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in Fields)
        {
            if (!keys.Add(field.Name))
            {
                throw InvalidBranch("DuplicateFieldName", field.Name);
            }
        }

        foreach (var page in Pages)
        {
            if (!keys.Add(page.Key))
            {
                throw new BusinessException(SufiFormsErrorCodes.FormDefinitionPageKeyConflict)
                    .WithData("pageKey", page.Key);
            }
        }

        var fieldNames = new HashSet<string>(Fields.Select(field => field.Name), StringComparer.OrdinalIgnoreCase);
        foreach (var field in Fields)
        {
            foreach (var rule in field.BranchRules)
            {
                ValidateRule(field.Name, rule, keys, fieldNames);
            }
        }

        foreach (var page in Pages)
        {
            foreach (var rule in page.BranchRules)
            {
                ValidateRule(page.Key, rule, keys, fieldNames);
            }
        }
    }

    // ── Publish lifecycle ────────────────────────────────────────

    /// <summary>
    /// Publishes this definition. Requires at least one non-layout field.
    /// Increments <see cref="SchemaVersion"/> only when called from Draft (i.e. after edits).
    /// </summary>
    internal void Publish(bool incrementVersion)
    {
        ValidateBranchGraph();
        if (!Fields.Any())
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionPublishRequiresFields);
        }

        if (incrementVersion)
        {
            SchemaVersion++;
        }

        PublishState = FormPublishState.Published;
    }

    /// <summary>Archives this definition; no new records accepted afterwards.</summary>
    internal void Archive()
    {
        PublishState = FormPublishState.Archived;
    }

    /// <summary>Reverts a published form back to Draft for editing; keeps the current SchemaVersion.</summary>
    internal void Unpublish()
    {
        PublishState = FormPublishState.Draft;
    }

    protected virtual void ValidateRule(string ownerKey, IFormBranchRule rule, HashSet<string> keys, HashSet<string> fieldNames)
    {
        if (!Enum.IsDefined(typeof(FormBranchConditionKind), rule.ConditionKind) ||
            !Enum.IsDefined(typeof(FormBranchAction), rule.Action))
        {
            throw InvalidBranch("UnknownRule", ownerKey);
        }

        var needsValue = rule.ConditionKind is FormBranchConditionKind.OptionEquals
            or FormBranchConditionKind.AnswerEquals
            or FormBranchConditionKind.AnswerContains
            or FormBranchConditionKind.FieldEquals;
        if (needsValue && rule.ConditionValue.IsNullOrWhiteSpace())
        {
            throw InvalidBranch("ConditionValueRequired", ownerKey);
        }

        if (rule.ConditionKind == FormBranchConditionKind.FieldEquals && rule.ConditionFieldKey.IsNullOrWhiteSpace())
        {
            throw InvalidBranch("ConditionFieldRequired", ownerKey);
        }

        if (!rule.ConditionFieldKey.IsNullOrWhiteSpace() && !fieldNames.Contains(rule.ConditionFieldKey))
        {
            throw InvalidBranch("UnknownConditionField", rule.ConditionFieldKey);
        }

        if (!rule.TargetKey.IsNullOrWhiteSpace() && !keys.Contains(rule.TargetKey))
        {
            throw InvalidBranch("UnknownTarget", rule.TargetKey);
        }
    }

    protected virtual BusinessException InvalidBranch(string reason, string? key = null)
    {
        var exception = new BusinessException(SufiFormsErrorCodes.FormBranchRuleInvalid);
        exception.WithData("reason", reason);
        if (!key.IsNullOrWhiteSpace())
        {
            exception.WithData("key", key);
        }

        return exception;
    }
}
