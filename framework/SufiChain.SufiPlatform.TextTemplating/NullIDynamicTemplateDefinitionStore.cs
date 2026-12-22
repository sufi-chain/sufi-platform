using System.Collections.Immutable;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.TextTemplating;

public class NullIDynamicTemplateDefinitionStore : IDynamicTemplateDefinitionStore, ISingletonDependency
{
    private readonly static Task<TemplateDefinition?> CachedTemplateResult = Task.FromResult((TemplateDefinition?)null);

    private readonly static Task<IReadOnlyList<TemplateDefinition>> CachedTemplatesResult = Task.FromResult((IReadOnlyList<TemplateDefinition>)Array.Empty<TemplateDefinition>().ToImmutableList());

    public Task<TemplateDefinition> GetAsync(string name)
    {
        throw new AbpException("Undefined template: " + name);
    }

    public Task<IReadOnlyList<TemplateDefinition>> GetAllAsync()
    {
        return CachedTemplatesResult;
    }

    public Task<TemplateDefinition?> GetOrNullAsync(string name)
    {
        return CachedTemplateResult;
    }
}
