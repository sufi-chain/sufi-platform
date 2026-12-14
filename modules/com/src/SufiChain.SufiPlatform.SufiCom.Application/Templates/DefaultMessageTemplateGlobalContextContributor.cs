using SufiChain.SufiPlatform.SufiCom.Templates;
using SufiChain.SufiPlatform.UI.Timing;
using Volo.Abp.DependencyInjection;

using Volo.Abp.MultiTenancy;
namespace SufiChain.SufiPlatform.SufiCom.Application.Templates;

public class DefaultMessageTemplateGlobalContextContributor :
    IMessageTemplateGlobalContextContributor,
    ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;
    private readonly IClock _clock;

    public DefaultMessageTemplateGlobalContextContributor(
        ICurrentTenant currentTenant,
        IClock clock)
    {
        _currentTenant = currentTenant;
        _clock = clock;
    }

    public virtual Task ContributeAsync(MessageTemplateGlobalContextContributionContext context)
    {
        context.GlobalContext["Culture"] = context.Culture ?? System.Globalization.CultureInfo.CurrentUICulture.Name;
        context.GlobalContext["Now"] = _clock.Now;
        context.GlobalContext["UtcNow"] = _clock.Now.ToUniversalTime();

        if (_currentTenant.Id.HasValue)
        {
            context.GlobalContext["TenantId"] = _currentTenant.Id.Value.ToString("D");
            if (!string.IsNullOrWhiteSpace(_currentTenant.Name))
            {
                context.GlobalContext["TenantName"] = _currentTenant.Name!;
            }
        }

        return Task.CompletedTask;
    }
}
