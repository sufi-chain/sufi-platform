using SufiChain.SufiPlatform.SufiForms.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Domain service responsible for FormDefinition lifecycle operations.
/// Does NOT inject <c>ICurrentUser</c> — pass user id from the application layer.
/// </summary>
public class FormDefinitionManager : DomainService
{
    protected IFormDefinitionRepository Repository { get; }

    public FormDefinitionManager(IFormDefinitionRepository repository)
    {
        Repository = repository;
    }

    /// <summary>
    /// Creates a new <see cref="FormDefinition"/> and verifies key uniqueness within tenant.
    /// </summary>
    public virtual async Task<FormDefinition> CreateAsync(
        string key,
        string name,
        string displayName,
        Guid? tenantId = null)
    {
        if (await Repository.KeyExistsAsync(key))
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionKeyAlreadyExists)
                .WithData("key", key);
        }

        return new FormDefinition(GuidGenerator.Create(), tenantId, key, name, displayName);
    }

    /// <summary>
    /// Updates the key of an existing definition, verifying uniqueness.
    /// </summary>
    public virtual async Task ChangeKeyAsync(FormDefinition definition, string newKey)
    {
        Check.NotNullOrWhiteSpace(newKey, nameof(newKey));

        if (await Repository.KeyExistsAsync(newKey, ignoringId: definition.Id))
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionKeyAlreadyExists)
                .WithData("key", newKey);
        }

        definition.SetKey(newKey);
    }

    /// <summary>
    /// Publishes the definition. Increments SchemaVersion when publishing from Draft
    /// (or re-publishing after edits).
    /// </summary>
    public virtual Task PublishAsync(FormDefinition definition)
    {
        bool increment = definition.PublishState == FormPublishState.Draft && definition.SchemaVersion > 0;
        // First publish does not increment (SchemaVersion stays 1); subsequent re-publishes after edits do.
        definition.Publish(increment);
        return Task.CompletedTask;
    }

    /// <summary>Archives the definition; prevents new records.</summary>
    public virtual Task ArchiveAsync(FormDefinition definition)
    {
        definition.Archive();
        return Task.CompletedTask;
    }

    /// <summary>Reverts an archived or published form back to Draft for editing.</summary>
    public virtual Task UnpublishAsync(FormDefinition definition)
    {
        definition.Unpublish();
        return Task.CompletedTask;
    }
}
