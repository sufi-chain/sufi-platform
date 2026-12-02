using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using SufiChain.SufiPlatform.UI.Blazor.Components;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Services.Layout;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Blazor.Tests.Layout;

public class SufiBreadcrumbsRenderTests : BunitContext
{
    private readonly DefaultPageLayout _layout = new();

    public SufiBreadcrumbsRenderTests()
    {
        Services.AddScoped<IPageLayout>(_ => _layout);
    }

    [Fact]
    public void Earlier_crumbs_are_links_and_only_the_last_is_current()
    {
        _layout.BreadcrumbItems.Add(new BreadcrumbItem("Administration", "/panel/admin/identity/users"));
        _layout.BreadcrumbItems.Add(new BreadcrumbItem("Users"));

        var cut = Render<SufiBreadcrumbs>(parameters => parameters.Add(component => component.ShowHome, false));

        var items = cut.FindAll("li.breadcrumb-item");
        items.Count.ShouldBe(2);
        items[0].QuerySelector("a")!.GetAttribute("href").ShouldBe("/panel/admin/identity/users");
        items[0].TextContent.ShouldContain("Administration");
        items[0].HasAttribute("aria-current").ShouldBeFalse();
        items[1].QuerySelector("a").ShouldBeNull();
        items[1].GetAttribute("aria-current").ShouldBe("page");
        items[1].TextContent.ShouldContain("Users");
        cut.FindAll("[aria-current='page']").Count.ShouldBe(1);
    }

    [Fact]
    public void Dom_order_stays_module_then_list_for_rtl()
    {
        _layout.BreadcrumbItems.Add(new BreadcrumbItem("مدیریت", "/panel/admin/identity/users"));
        _layout.BreadcrumbItems.Add(new BreadcrumbItem("کاربران"));

        var cut = Render<SufiBreadcrumbs>(parameters => parameters.Add(component => component.ShowHome, false));
        var html = cut.Markup;
        var moduleAt = html.IndexOf("مدیریت", StringComparison.Ordinal);
        var listAt = html.IndexOf("کاربران", StringComparison.Ordinal);
        moduleAt.ShouldBeGreaterThanOrEqualTo(0);
        listAt.ShouldBeGreaterThan(moduleAt);

        var css = File.ReadAllText(FindThemeCss());
        css.ShouldContain("flex-direction: row");
        css.ShouldNotContain("flex-direction: row-reverse");
    }

    private static string FindThemeCss()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "independent-projects/sufi-theme/src/SufiChain.SufiTheme.Blazor/wwwroot/sufi-theme.css");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("sufi-theme.css");
    }
}
