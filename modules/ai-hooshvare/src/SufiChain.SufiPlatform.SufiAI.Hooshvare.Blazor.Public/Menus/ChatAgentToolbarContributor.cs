using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;
using SufiChain.SufiPlatform.UI.Toolbars;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Menus;

public class ChatAgentToolbarContributor : IToolbarContributor
{
    private const string SufiMainToolbar = "SufiMain";

    public virtual Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
    {
        if (context.Toolbar.Name == SufiMainToolbar || context.Toolbar.Name == StandardToolbars.Main)
        {
            context.Toolbar.Items.Add(new ToolbarItem(typeof(ChatAgentToolbarButton), order: 180));
        }

        return Task.CompletedTask;
    }
}
