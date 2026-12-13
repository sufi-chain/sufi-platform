using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Branding.Tenancy;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Branding;

[DependsOn(
    typeof(SufiBrandingDomainSharedModule)
)]
public class SufiBrandingDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        Configure<BrandingOptions>(options =>
        {
            var section = configuration.GetSection("Branding");

            var baseDomains = section.GetSection("BaseDomains").Get<string[]>();
            if (baseDomains != null)
            {
                foreach (var domain in baseDomains)
                {
                    if (!string.IsNullOrWhiteSpace(domain))
                    {
                        options.BaseDomains.Add(domain);
                    }
                }
            }

            var domainFormats = section.GetSection("DomainFormats").Get<string[]>();
            if (domainFormats != null)
            {
                foreach (var format in domainFormats)
                {
                    if (!string.IsNullOrWhiteSpace(format))
                    {
                        options.DomainFormats.Add(format);
                    }
                }
            }

            // Default development base domain when no explicit resolver format is configured.
            if (options.BaseDomains.Count == 0 && options.DomainFormats.Count == 0)
            {
                options.BaseDomains.Add("sufiplatform.local");
            }
        });
    }
}
