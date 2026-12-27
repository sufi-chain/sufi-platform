using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks;

namespace SufiChain.SufiPlatform.SufiWorks.Pages.Projects;

/// <summary>
/// Loads the public-access hint on its own so that state update does not re-render
/// <see cref="ProjectList"/> and make <c>SbDataGrid</c> fetch the project list again.
/// </summary>
public partial class ProjectListPublicAccessHint : HelpDeskComponentBase
{
    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;

    private IHelpDeskProjectAppService ProjectAppService => LazyGetRequiredService(ref _projectAppService);
    private IHelpDeskProjectAppService? _projectAppService;

    private bool _ready;
    private bool _dismissed;
    private bool _anyKnowledgeBaseIsPublic;

    private bool ShowHint =>
        _ready && SufiWorksPublicAccessHint.ShouldShow(_dismissed, _anyKnowledgeBaseIsPublic);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!firstRender)
        {
            return;
        }

        _dismissed = await ReadDismissedAsync();
        try
        {
            var result = await ProjectAppService.GetListAsync(new GetHelpDeskProjectsInput
            {
                IsKnowledgeBasePublic = true,
                SkipCount = 0,
                MaxResultCount = 1
            });
            _anyKnowledgeBaseIsPublic = result.TotalCount > 0;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Could not check whether any knowledge base is public.");
            _anyKnowledgeBaseIsPublic = false;
        }

        _ready = true;
        await InvokeStateHasChangedSafeAsync();
    }

    private async Task<bool> ReadDismissedAsync()
    {
        try
        {
            var value = await JsRuntime.InvokeAsync<string?>("localStorage.getItem", SufiWorksPublicAccessHint.StorageKey);
            return string.Equals(value, "1", StringComparison.Ordinal);
        }
        catch (Exception exception)
        {
            Logger.LogDebug(exception, "Could not read the public-access hint dismissal.");
            return false;
        }
    }

    private async Task DismissAsync()
    {
        _dismissed = true;
        try
        {
            await JsRuntime.InvokeVoidAsync("localStorage.setItem", SufiWorksPublicAccessHint.StorageKey, "1");
        }
        catch (Exception exception)
        {
            Logger.LogDebug(exception, "Could not remember the public-access hint dismissal.");
        }
    }
}
