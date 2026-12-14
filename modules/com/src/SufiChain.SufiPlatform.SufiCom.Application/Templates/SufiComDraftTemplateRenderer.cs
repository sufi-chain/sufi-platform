using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.TextTemplating;
using SufiChain.SufiPlatform.TextTemplating.Scriban;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Renders unsaved template content with the ABP Scriban engine.
/// Exposed only as itself so it does not replace the stored-template engine.
/// </summary>
[ExposeServices(typeof(SufiComDraftTemplateRenderer))]
public class SufiComDraftTemplateRenderer : ScribanTemplateRenderingEngine, ITransientDependency
{
    public SufiComDraftTemplateRenderer(
        ITemplateDefinitionManager templateDefinitionManager,
        ITemplateContentProvider templateContentProvider,
        IStringLocalizerFactory stringLocalizerFactory)
        : base(templateDefinitionManager, templateContentProvider, stringLocalizerFactory)
    {
    }

    public virtual async Task<string> RenderDraftAsync(
        string content,
        string? culture,
        Dictionary<string, object> globalContext)
    {
        var definition = new TemplateDefinition("SufiCom.Draft", typeof(SufiComResource), defaultCultureName: "en")
            .WithScribanEngine();

        if (string.IsNullOrWhiteSpace(culture))
        {
            return await RenderTemplateContentWithScribanAsync(definition, content, globalContext, globalContext);
        }

        using (CultureHelper.Use(culture))
        {
            return await RenderTemplateContentWithScribanAsync(definition, content, globalContext, globalContext);
        }
    }
}
