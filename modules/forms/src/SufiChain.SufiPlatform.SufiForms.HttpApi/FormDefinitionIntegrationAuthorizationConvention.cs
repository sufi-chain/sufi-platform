using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;
using SufiChain.SufiPlatform.SufiForms.Integration;
using SufiChain.SufiPlatform.SufiForms.Permissions;

namespace SufiChain.SufiPlatform.SufiForms;

/// <summary>
/// SEC-20: form integration services stay callable in-process (public CMS, ticket
/// intake, live chat). Their conventional HTTP controllers require a forms permission.
/// </summary>
public sealed class FormDefinitionIntegrationAuthorizationConvention : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            if (typeof(IFormDefinitionIntegrationService).IsAssignableFrom(controller.ControllerType))
            {
                controller.Filters.Add(new AuthorizeFilter(SufiFormsPermissions.Forms.Default));
            }

            if (typeof(IFormChatIntakeIntegrationService).IsAssignableFrom(controller.ControllerType))
            {
                controller.Filters.Add(new AuthorizeFilter(SufiFormsPermissions.Records.Edit));
            }

            if (typeof(IFormRecordIntegrationService).IsAssignableFrom(controller.ControllerType))
            {
                controller.Filters.Add(new AuthorizeFilter(SufiFormsPermissions.Records.Default));
            }
        }
    }
}
