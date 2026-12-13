using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Pages;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

/// <summary>Insert-section dialog: saved section templates, or a description the assistant turns into a new section.</summary>
public partial class CmsSectionGallery : CMSComponentBase
{
    [Inject] protected IPageAppService PageAppService { get; set; } = default!;

    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter] public EventCallback<SectionTemplateDto> OnTemplateSelected { get; set; }
    [Parameter] public EventCallback<string> OnAskAssistant { get; set; }
    [Parameter] public bool AssistantAvailable { get; set; } = true;

    private List<SectionTemplateDto> _templates = [];
    private string? _description;
    private bool _wasOpen;

    protected override async Task OnParametersSetAsync()
    {
        if (Open && !_wasOpen)
        {
            _description = null;
            IsLoading = true;
            try
            {
                _templates = await PageAppService.GetSectionTemplatesAsync();
            }
            catch (Exception exception)
            {
                await HandleErrorAsync(exception);
            }
            finally
            {
                IsLoading = false;
            }
        }

        _wasOpen = Open;
    }

    private async Task SelectAsync(SectionTemplateDto template)
    {
        await OpenChanged.InvokeAsync(false);
        await OnTemplateSelected.InvokeAsync(template);
    }

    private async Task AskAsync()
    {
        if (string.IsNullOrWhiteSpace(_description))
        {
            return;
        }

        var description = _description.Trim();
        await OpenChanged.InvokeAsync(false);
        await OnAskAssistant.InvokeAsync(description);
    }
}
