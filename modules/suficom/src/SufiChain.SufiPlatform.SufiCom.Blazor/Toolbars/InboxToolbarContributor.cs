using System.Threading.Tasks;
using SufiChain.SufiPlatform.UI.Toolbars;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;

/// <summary>
/// Contributes the inbox bell widget to the host toolbar so it appears next to
/// language and theme switches in the SufiTheme icon rail footer.
/// </summary>
/// <remarks>
/// The constant <c>SufiMain</c> matches <c>SufiChain.SufiTheme.SufiToolbars.Main</c>
/// without taking a direct dependency on the SufiTheme product package.
/// </remarks>
public class InboxToolbarContributor : IToolbarContributor
{
    /// <summary>
    /// Default name for the SufiTheme main toolbar that hosts language/theme switches.
    /// </summary>
    public const string DefaultToolbarName = "SufiMain";

    /// <summary>
    /// Order placed between the theme switch (100) and language switch (200);
    /// before the chat inbox icon (150) when both modules are installed.
    /// </summary>
    public const int DefaultOrder = 140;

    public Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
    {
        if (context.Toolbar.Name != DefaultToolbarName)
        {
            return Task.CompletedTask;
        }

        context.Toolbar.Items.Add(new ToolbarItem(typeof(InboxBellWidget), DefaultOrder));
        return Task.CompletedTask;
    }
}
