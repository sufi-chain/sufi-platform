using System.Globalization;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.TextTemplating;

public class TemplateContentProvider : ITemplateContentProvider, ITransientDependency
{
    public IServiceScopeFactory ServiceScopeFactory { get; }
    public SufiTextTemplatingOptions Options { get; }
    private readonly ITemplateDefinitionManager _templateDefinitionManager;

    public TemplateContentProvider(
        ITemplateDefinitionManager templateDefinitionManager,
        IServiceScopeFactory serviceScopeFactory,
        IOptions<SufiTextTemplatingOptions> options)
    {
        ServiceScopeFactory = serviceScopeFactory;
        Options = options.Value;
        _templateDefinitionManager = templateDefinitionManager;
    }

    public virtual async Task<string?> GetContentOrNullAsync(
        [NotNull] string templateName,
        string? cultureName = null,
        bool tryDefaults = true,
        bool useCurrentCultureIfCultureNameIsNull = true)
    {
        var template = await _templateDefinitionManager.GetAsync(templateName);
        return await GetContentOrNullAsync(
            template,
            cultureName,
            tryDefaults,
            useCurrentCultureIfCultureNameIsNull);
    }

    public virtual async Task<string?> GetContentOrNullAsync(
        [NotNull] TemplateDefinition templateDefinition,
        string? cultureName = null,
        bool tryDefaults = true,
        bool useCurrentCultureIfCultureNameIsNull = true)
    {
        Check.NotNull(templateDefinition, nameof(templateDefinition));

        if (!Options.ContentContributors.Any())
        {
            throw new AbpException(
                $"No template content contributor was registered. Use {nameof(SufiTextTemplatingOptions)} to register contributors!"
            );
        }

        using (var scope = ServiceScopeFactory.CreateScope())
        {
            string? templateString = null;

            if (cultureName == null && useCurrentCultureIfCultureNameIsNull)
            {
                cultureName = CultureInfo.CurrentUICulture.Name;
            }

            var contributors = CreateTemplateContentContributors(scope.ServiceProvider);

            //Try to get from the requested culture
            templateString = await GetContentOrNullAsync(
                contributors,
                new TemplateContentContributorContext(
                    templateDefinition,
                    scope.ServiceProvider,
                    cultureName
                )
            );

            if (templateString != null)
            {
                return templateString;
            }

            if (!tryDefaults)
            {
                return null;
            }

            //Try to get from same culture without country code
            if (cultureName != null && cultureName.Contains("-")) //Example: "tr-TR"
            {
                templateString = await GetContentOrNullAsync(
                    contributors,
                    new TemplateContentContributorContext(
                        templateDefinition,
                        scope.ServiceProvider,
                        CultureHelper.GetBaseCultureName(cultureName)
                    )
                );

                if (templateString != null)
                {
                    return templateString;
                }
            }

            if (templateDefinition.IsInlineLocalized)
            {
                //Try to get culture independent content
                templateString = await GetContentOrNullAsync(
                    contributors,
                    new TemplateContentContributorContext(
                        templateDefinition,
                        scope.ServiceProvider,
                        null
                    )
                );

                if (templateString != null)
                {
                    return templateString;
                }
            }
            else
            {
                //Try to get from default culture
                if (templateDefinition.DefaultCultureName != null)
                {
                    templateString = await GetContentOrNullAsync(
                        contributors,
                        new TemplateContentContributorContext(
                            templateDefinition,
                            scope.ServiceProvider,
                            templateDefinition.DefaultCultureName
                        )
                    );

                    if (templateString != null)
                    {
                        return templateString;
                    }
                }
            }
        }

        //Not found
        return null;
    }

    protected virtual ITemplateContentContributor[] CreateTemplateContentContributors(IServiceProvider serviceProvider)
    {
        return Options.ContentContributors
            .Select(type => (ITemplateContentContributor)serviceProvider.GetRequiredService(type))
            .Reverse()
            .ToArray();
    }

    protected virtual async Task<string?> GetContentOrNullAsync(
        ITemplateContentContributor[] contributors,
        TemplateContentContributorContext context)
    {
        foreach (var contributor in contributors)
        {
            var templateString = await contributor.GetOrNullAsync(context);
            if (templateString != null)
            {
                return templateString;
            }
        }

        return null;
    }
}
