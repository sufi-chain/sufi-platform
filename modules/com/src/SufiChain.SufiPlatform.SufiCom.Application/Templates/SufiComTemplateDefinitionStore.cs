using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.TextTemplating;
using SufiChain.SufiPlatform.TextTemplating.Scriban;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IDynamicTemplateDefinitionStore))]
public class SufiComTemplateDefinitionStore : IDynamicTemplateDefinitionStore, ISingletonDependency
{
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public SufiComTemplateDefinitionStore(IServiceScopeFactory serviceScopeFactory)
    {
        _serviceScopeFactory = serviceScopeFactory;
    }

    public virtual async Task<TemplateDefinition> GetAsync(string name)
    {
        var template = await GetOrNullAsync(name);
        if (template == null)
        {
            throw new AbpException("Undefined Communication template: " + name);
        }

        return template;
    }

    public virtual async Task<IReadOnlyList<TemplateDefinition>> GetAllAsync()
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IMessageTemplateRepository>();
        var templates = await repository.GetListAsync();

        return templates
            .Select(template => template.TemplateKey)
            .Distinct()
            .Select(CreateDefinition)
            .ToImmutableList();
    }

    public virtual async Task<TemplateDefinition?> GetOrNullAsync(string name)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IMessageTemplateRepository>();
        var templates = await repository.GetListAsync(templateKey: name);

        return templates.Any() ? CreateDefinition(name) : null;
    }

    private static TemplateDefinition CreateDefinition(string name)
    {
        return new TemplateDefinition(name, typeof(SufiComResource), defaultCultureName: "en")
            .WithScribanEngine();
    }
}
