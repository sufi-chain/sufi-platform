using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;
using SufiChain.SufiPlatform.SufiCom.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// SEC-20: <see cref="SmsProviderFactory"/> is an internal resolver. Conventional
/// controllers publish it because the SufiCom application assembly is exposed.
/// The HTTP surface uses the same permission as voice provider configuration.
/// The class itself stays unauthorized so anonymous OTP can still resolve a provider in-process.
/// </summary>
public sealed class SmsProviderFactoryHttpAuthorizationConvention : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            if (controller.ControllerType != typeof(SmsProviderFactory))
            {
                continue;
            }

            controller.Filters.Add(new AuthorizeFilter(SufiComPermissions.Admin.Configuration.Manage));
        }
    }
}
