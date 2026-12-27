using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

/// <summary>
/// CategoryNavigationTab needs Menus/KB services that bUnit cannot host lightly.
/// This probe pins the #418 fix: RegisterAdd must InvokeAsync + StateHasChanged
/// so a fixed CascadingValue of ProjectSettingsSectionActions re-renders the child.
/// </summary>
public class CategoryNavigationSectionActionsTests : BunitContext
{
    [Fact]
    public void InvokeAdd_opens_dialog_when_register_uses_invoke_async_and_state_has_changed()
    {
        var actions = new ProjectSettingsSectionActions();
        var cut = Render<CascadingValue<ProjectSettingsSectionActions>>(parameters => parameters
            .Add(p => p.Value, actions)
            .Add(p => p.IsFixed, true)
            .AddChildContent<MenuAddProbe>());

        var probe = cut.FindComponent<MenuAddProbe>();
        Assert.False(probe.Instance.DialogOpen);

        actions.InvokeAdd(ProjectSettingsSections.Menu);

        cut.WaitForAssertion(() =>
        {
            Assert.True(probe.Instance.DialogOpen);
            Assert.Contains("DisplayName", cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("empty-primary-add", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Empty_state_keeps_primary_add_when_section_actions_are_null()
    {
        var cut = Render<MenuAddProbe>(parameters => parameters
            .Add(p => p.ForceNullSectionActions, true));

        Assert.Contains("empty-primary-add", cut.Markup, StringComparison.Ordinal);
    }

    private sealed class MenuAddProbe : ComponentBase
    {
        [CascadingParameter]
        public ProjectSettingsSectionActions? SectionActions { get; set; }

        [Parameter]
        public bool ForceNullSectionActions { get; set; }

        public bool DialogOpen { get; private set; }

        protected override void OnInitialized()
        {
            if (ForceNullSectionActions)
            {
                return;
            }

            SectionActions?.RegisterAdd(
                ProjectSettingsSections.Menu,
                "Add menu item",
                () => _ = InvokeAsync(() =>
                {
                    DialogOpen = true;
                    StateHasChanged();
                    return Task.CompletedTask;
                }));
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            var actions = ForceNullSectionActions ? null : SectionActions;
            if (actions == null)
            {
                builder.OpenElement(0, "button");
                builder.AddAttribute(1, "class", "empty-primary-add");
                builder.AddContent(2, "Add");
                builder.CloseElement();
            }
            else
            {
                builder.OpenElement(3, "span");
                builder.AddContent(4, "empty text only");
                builder.CloseElement();
            }

            if (DialogOpen)
            {
                builder.OpenElement(5, "div");
                builder.AddAttribute(6, "role", "dialog");
                builder.OpenElement(7, "label");
                builder.AddContent(8, "DisplayName");
                builder.CloseElement();
                builder.CloseElement();
            }
        }
    }
}
