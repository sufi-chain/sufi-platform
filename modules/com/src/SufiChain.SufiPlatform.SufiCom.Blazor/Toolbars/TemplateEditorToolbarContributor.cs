using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiCom.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;

public class TemplateEditorToolbarContributor : IEditorToolbarContributor
{
    public int Order => 80;

    public string? Scope => "communication-template";

    public SbEditorSurface Surfaces => SbEditorSurface.Toolbar | SbEditorSurface.Code;

    public Task ConfigureAsync(EditorToolbarContext context)
    {
        context.Items.Add(new EditorToolbarItem
        {
            Id = "communication-template-variables",
            Group = "custom",
            Order = 10,
            Icon = "{{ }}",
            Tooltip = context.ServiceProvider.GetRequiredService<IStringLocalizer<SufiComResource>>()["Variables"],
            IsVisible = _ => context.ServiceProvider.GetService<MarkEditorToolbarActionService>()?.CanUseVariables == true,
            OnClickAsync = async actionContext =>
            {
                var service = actionContext.ServiceProvider.GetService<MarkEditorToolbarActionService>();
                if (service?.CanUseVariables == true)
                {
                    await service.RequestVariablesAsync();
                }
            }
        });

        return Task.CompletedTask;
    }
}
