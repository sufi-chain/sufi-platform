using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Public.Components;

/// <summary>
/// Embeddable public form component. Loads a published, active form by <see cref="FormKey"/> and submits anonymously.
/// </summary>
public partial class SufiDynamicForm : SufiFormsPublicComponentBase
{
    [Parameter] public string FormKey { get; set; } = default!;
    [Parameter] public bool ShowTitle { get; set; } = true;
    [Parameter] public bool ShowDescription { get; set; } = true;
    [Parameter] public bool ShowResetAfterSubmit { get; set; } = true;
    [Parameter] public string? SubmitLabel { get; set; }
    [Parameter] public string? SuccessMessage { get; set; }
    [Parameter] public EventCallback<Dictionary<string, object?>> OnSubmitted { get; set; }

    [Inject] protected IPublicFormAppService PublicFormAppService { get; set; } = default!;

    private FormDefinitionDto? _definition;
    private Dictionary<string, object?> _values = new();
    private bool _isLoading;
    private bool _isSubmitting;
    private bool _submitted;

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();

        if (!string.IsNullOrWhiteSpace(FormKey))
        {
            await LoadDefinitionAsync();
        }
    }

    private async Task LoadDefinitionAsync()
    {
        _isLoading = true;
        _submitted = false;
        _values = new();

        try
        {
            _definition = await PublicFormAppService.GetPublishedByKeyAsync(FormKey);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
            _definition = null;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task SubmitAsync()
    {
        if (_definition == null) return;

        _isSubmitting = true;
        try
        {
            await PublicFormAppService.SubmitAsync(FormKey, new PublicFormSubmitInput
            {
                Values = _values
            });

            _submitted = true;
            await OnSubmitted.InvokeAsync(_values);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _isSubmitting = false;
        }
    }

    private Task ResetAsync()
    {
        _submitted = false;
        _values = new();
        return Task.CompletedTask;
    }
}
