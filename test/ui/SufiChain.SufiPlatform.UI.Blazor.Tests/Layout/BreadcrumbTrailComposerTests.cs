using Shouldly;
using SufiChain.SufiPlatform.UI.Layout;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Blazor.Tests.Layout;

public class BreadcrumbTrailComposerTests
{
    [Fact]
    public void List_trail_is_module_then_list_and_only_the_last_is_current()
    {
        var menu = new[]
        {
            new BreadcrumbItem("Administration"),
            new BreadcrumbItem("Identity"),
            new BreadcrumbItem("Users", "/panel/admin/identity/users")
        };

        var trail = BreadcrumbTrailComposer.Compose(menu, "Users", extra: null);

        trail.Select(item => item.Text).ShouldBe(new[] { "Administration", "Identity", "Users" });
        trail[^1].Url.ShouldBeNull();
        trail[0].Url.ShouldBe("/panel/admin/identity/users");
        trail[1].Url.ShouldBe("/panel/admin/identity/users");
        trail.Count(item => item.Text == "Users").ShouldBe(1);
    }

    [Fact]
    public void Entity_name_is_the_last_crumb_and_the_list_stays_a_link()
    {
        var menu = new[]
        {
            new BreadcrumbItem("Administration"),
            new BreadcrumbItem("Identity"),
            new BreadcrumbItem("Users", "/panel/admin/identity/users")
        };

        var trail = BreadcrumbTrailComposer.Compose(
            menu,
            "Edit user",
            [new BreadcrumbItem("ada")]);

        trail.Select(item => item.Text).ShouldBe(new[] { "Administration", "Identity", "Users", "ada" });
        trail[^1].Url.ShouldBeNull();
        trail[2].Url.ShouldBe("/panel/admin/identity/users");
        trail.ShouldNotContain(item => item.Text == "Edit user");
    }

    [Fact]
    public void Repeated_module_name_collapses_to_one_crumb()
    {
        var menu = new[]
        {
            new BreadcrumbItem("هوشواره‌ها"),
            new BreadcrumbItem("هوشواره‌ها", "/panel/admin/ai/hooshvare")
        };

        var trail = BreadcrumbTrailComposer.Compose(menu, "هوشواره‌ها", extra: null);

        trail.Count.ShouldBe(1);
        trail[0].Text.ShouldBe("هوشواره‌ها");
        trail[0].Url.ShouldBeNull();
    }

    [Fact]
    public void Nested_model_trail_keeps_workspace_then_model_name()
    {
        var menu = new[]
        {
            new BreadcrumbItem("هوشواره‌ها"),
            new BreadcrumbItem("فضاهای کاری", "/panel/admin/ai/workspaces")
        };

        var trail = BreadcrumbTrailComposer.Compose(
            menu,
            "Model configurations — Demo",
            [
                new BreadcrumbItem("Demo", "/panel/admin/ai/workspaces/1/edit"),
                new BreadcrumbItem("gpt-4o")
            ]);

        trail.Select(item => item.Text).ShouldBe(new[] { "هوشواره‌ها", "فضاهای کاری", "Demo", "gpt-4o" });
        trail[1].Url.ShouldBe("/panel/admin/ai/workspaces");
        trail[2].Url.ShouldBe("/panel/admin/ai/workspaces/1/edit");
        trail[^1].Url.ShouldBeNull();
    }
}
