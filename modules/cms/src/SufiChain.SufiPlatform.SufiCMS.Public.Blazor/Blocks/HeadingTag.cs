using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>Renders <c>h1</c>-<c>h6</c> so blocks fit the heading outline of the page they are placed in.</summary>
public class HeadingTag : ComponentBase
{
    [Parameter] public int Level { get; set; } = 2;
    [Parameter] public string? Class { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "h" + Math.Clamp(Level, 1, 6));
        if (!string.IsNullOrWhiteSpace(Class))
        {
            builder.AddAttribute(1, "class", Class);
        }

        builder.AddContent(2, ChildContent);
        builder.CloseElement();
    }
}
