using System.Globalization;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.TextTemplating;
using Volo.Abp.DependencyInjection;

using Volo.Abp.MultiTenancy;
namespace SufiChain.SufiPlatform.SufiCom.Templates;

public class SufiComTemplateContentContributor : ITemplateContentContributor, ITransientDependency
{
    private readonly IMessageTemplateRepository _templateRepository;
    private readonly ICurrentTenant _currentTenant;

    public SufiComTemplateContentContributor(
        IMessageTemplateRepository templateRepository,
        ICurrentTenant currentTenant)
    {
        _templateRepository = templateRepository;
        _currentTenant = currentTenant;
    }

    public virtual async Task<string?> GetOrNullAsync(TemplateContentContributorContext context)
    {
        var culture = context.Culture ?? CultureInfo.CurrentUICulture.Name;
        var template = await _templateRepository.GetWithFallbackAsync(
            context.TemplateDefinition.Name,
            culture,
            _currentTenant.Id);

        return template == null
            ? null
            : TemplateContentAnalyzer.NormalizeLegacySyntax(template.Content);
    }
}
