using System.Reflection;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Shouldly;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.ApiExploring;
using SufiChain.SufiPlatform.AspNetCore.Mvc.ApplicationConfigurations;
using Xunit;

namespace SufiChain.SufiPlatform.AspNetCore.Mvc.Tests;

public class SufiControllerFeatureProviderTests
{
    [Fact]
    public void Removes_the_replaced_abp_controllers_and_keeps_sufi_controllers()
    {
        var feature = new ControllerFeature();
        feature.Controllers.Add(typeof(Volo.Abp.AspNetCore.Mvc.ApiExploring.AbpApiDefinitionController).GetTypeInfo());
        feature.Controllers.Add(typeof(Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.AbpApplicationConfigurationController).GetTypeInfo());
        feature.Controllers.Add(typeof(Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.AbpApplicationLocalizationController).GetTypeInfo());
        feature.Controllers.Add(typeof(SufiApiDefinitionController).GetTypeInfo());
        feature.Controllers.Add(typeof(SufiApplicationConfigurationController).GetTypeInfo());
        feature.Controllers.Add(typeof(SufiApplicationLocalizationController).GetTypeInfo());

        new SufiControllerFeatureProvider().PopulateFeature([], feature);

        feature.Controllers.Select(controller => controller.FullName).ShouldBe(
        [
            typeof(SufiApiDefinitionController).FullName,
            typeof(SufiApplicationConfigurationController).FullName,
            typeof(SufiApplicationLocalizationController).FullName
        ], ignoreOrder: true);
    }
}
