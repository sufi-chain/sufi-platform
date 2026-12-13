using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>CMS-36. Page create and the list defaults stay on Pages permissions.</summary>
public class CmsPageListDefaultsTests
{
    [Fact]
    public async Task CreateAsync_PagesCreateOnly_Succeeds()
    {
        var policies = typeof(PageAppService)
            .GetMethod(nameof(PageAppService.CreateAsync))!
            .GetCustomAttributes<AuthorizeAttribute>()
            .Select(attribute => attribute.Policy)
            .ToList();
        policies.ShouldBe(new[] { CMSPermissions.Pages.Create });
        policies.ShouldNotContain(CMSPermissions.SiteSettings.Default);

        var repository = Substitute.For<ISiteSettingsRepository>();
        var settings = new SiteSettings(Guid.NewGuid(), "fa");
        settings.CompleteOnboarding();
        repository.FindCurrentAsync(Arg.Any<CancellationToken>()).Returns(settings);
        var provider = new CmsSiteSettingsProvider(
            repository,
            SimpleGuidGenerator.Instance,
            Substitute.For<ICurrentTenant>(),
            Substitute.For<ISettingProvider>());
        var service = new PageAppService(
            Substitute.For<IPageRepository>(),
            null!,
            null!,
            provider,
            null!,
            null!,
            null!,
            Substitute.For<IPermissionChecker>());

        var defaults = await service.GetListDefaultsAsync();

        defaults.DefaultCulture.ShouldBe("fa");
        defaults.OnboardingCompleted.ShouldBeTrue();
        defaults.EnabledCultures.ShouldContain(culture => culture.Name == "fa");
    }
}
