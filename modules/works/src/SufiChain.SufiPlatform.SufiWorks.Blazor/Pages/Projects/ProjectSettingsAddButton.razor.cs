using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiWorks.Pages.Projects;

public partial class ProjectSettingsAddButton
{
    [Parameter] public string Label { get; set; } = string.Empty;

    [Parameter] public EventCallback OnClick { get; set; }
}
