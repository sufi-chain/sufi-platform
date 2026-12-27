using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using Volo.Abp.ObjectExtending;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class HelpDeskProject : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public string Slug { get; protected set; } = string.Empty;

    /// <summary>English ticket prefix and file-folder name. Empty until the project is given one. Immutable after that.</summary>
    public string? Key { get; protected set; }
    public string? Description { get; protected set; }
    public StorageType StorageType { get; protected set; } = StorageType.None;
    public bool IsActive { get; protected set; }

    /// <summary>
    /// Whether anonymous visitors can open this project's knowledge base.
    /// </summary>
    public bool IsKnowledgeBasePublic { get; protected set; } = HelpDeskConsts.DefaultIsKnowledgeBasePublic;

    public string DefaultLanguage { get; protected set; } = "en";

    /// <summary>Serialized <see cref="HelpDeskProjectLanguageDto"/> list.</summary>
    public string? LanguagesJson { get; protected set; }

    protected HelpDeskProject()
    {
        ExtraProperties = new ExtraPropertyDictionary();
        this.SetDefaultsForExtraProperties();
    }

    public HelpDeskProject(
        Guid id,
        string name,
        string slug,
        Guid? tenantId = null) : base(id)
    {
        ExtraProperties = new ExtraPropertyDictionary();
        this.SetDefaultsForExtraProperties();
        TenantId = tenantId;
        SetName(name);
        SetSlug(slug);
        IsActive = true;
        IsKnowledgeBasePublic = HelpDeskConsts.DefaultIsKnowledgeBasePublic;
        DefaultLanguage = "en";
    }

    public virtual void SetIsKnowledgeBasePublic(bool isPublic)
    {
        IsKnowledgeBasePublic = isPublic;
    }

    public virtual void SetDefaultLanguage(string languageCode)
    {
        DefaultLanguage = Check.NotNullOrWhiteSpace(languageCode, nameof(languageCode), HelpDeskConsts.MaxLanguageCodeLength)
            .Trim()
            .ToLowerInvariant();
    }

    public virtual void SetLanguagesJson(string? languagesJson)
    {
        LanguagesJson = string.IsNullOrWhiteSpace(languagesJson)
            ? null
            : Check.Length(languagesJson, nameof(languagesJson), HelpDeskConsts.MaxLanguagesJsonLength);
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), HelpDeskConsts.MaxProjectNameLength);
    }

    public virtual void SetSlug(string slug)
    {
        Slug = Check.NotNullOrWhiteSpace(slug, nameof(slug), HelpDeskConsts.MaxProjectSlugLength);
    }

    public virtual void SetKey(string key)
    {
        key = HelpDeskProjectKeyNormalizer.Normalize(key);
        if (!string.IsNullOrEmpty(Key))
        {
            if (!string.Equals(Key, key, StringComparison.Ordinal))
            {
                throw new BusinessException(HelpDeskErrorCodes.ProjectKeyImmutable)
                    .WithData("Key", Key);
            }

            return;
        }

        Key = key;
    }

    public virtual void Activate()
    {
        IsActive = true;
    }

    public virtual void Deactivate()
    {
        IsActive = false;
    }

    public virtual void SetDescription(string? description)
    {
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public virtual void SetStorageType(StorageType storageType)
    {
        StorageType = storageType;
    }
}
