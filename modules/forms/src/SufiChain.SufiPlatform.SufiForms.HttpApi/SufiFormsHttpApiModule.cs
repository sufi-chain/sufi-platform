using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiForms;

[DependsOn(
    typeof(SufiFormsApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule))]
public class SufiFormsHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            // Integration services are in-process contracts. This flag is what publishes
            // them under /integration-api. HTTP callers still need the permission filter below.
            options.ExposeIntegrationServices = true;
        });
        context.Services.Configure<MvcOptions>(options =>
        {
            options.Conventions.Add(new FormDefinitionIntegrationAuthorizationConvention());
        });
        context.Services.Configure<AbpRequestLocalizationOptions>(options =>
        {
            options.RequestLocalizationOptionConfigurators.Add((_, localizationOptions) =>
            {
                localizationOptions.RequestCultureProviders.Insert(0, new FormsRouteRequestCultureProvider());
                return Task.CompletedTask;
            });
        });
        context.Services.AddFormsPublicSubmitRateLimiter();
    }
}

/// <summary>
/// Culture-prefixed public form pages (<c>/{culture}/forms/{key}</c>) take their culture from the URL.
/// </summary>
public class FormsRouteRequestCultureProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        if (!HttpMethods.IsGet(httpContext.Request.Method) && !HttpMethods.IsHead(httpContext.Request.Method))
        {
            return Null();
        }

        var segments = (httpContext.Request.Path.Value ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length != 3 || !segments[1].Equals("forms", StringComparison.OrdinalIgnoreCase))
        {
            return Null();
        }

        var culture = ResolveCulture(segments[0]);
        return culture == null
            ? Null()
            : Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult(culture, culture));
    }

    private static string? ResolveCulture(string segment)
    {
        var language = segment.Split('-')[0];
        if (language.Length is < 2 or > 3 || !language.All(char.IsAsciiLetter)
            || !segment.All(character => char.IsAsciiLetterOrDigit(character) || character == '-'))
        {
            return null;
        }

        try
        {
            var name = CultureInfo.GetCultureInfo(segment, predefinedOnly: true).TwoLetterISOLanguageName;
            return string.IsNullOrWhiteSpace(name) ? null : name;
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    private static Task<ProviderCultureResult?> Null()
    {
        return Task.FromResult<ProviderCultureResult?>(null);
    }
}
