using SufiChain.SufiPlatform.SufiForms.Etos;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Invalidates the published-schema cache when a form definition is published.
/// </summary>
public class FormDefinitionPublishedCacheInvalidator
    : IDistributedEventHandler<FormDefinitionPublishedEto>, ITransientDependency
{
    protected FormSchemaCache SchemaCache { get; }

    public FormDefinitionPublishedCacheInvalidator(FormSchemaCache schemaCache)
    {
        SchemaCache = schemaCache;
    }

    public virtual Task HandleEventAsync(FormDefinitionPublishedEto eventData) =>
        SchemaCache.InvalidateAsync(eventData.FormKey);
}
