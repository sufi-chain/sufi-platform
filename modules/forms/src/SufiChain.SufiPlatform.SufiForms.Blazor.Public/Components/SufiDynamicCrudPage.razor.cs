using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Overlays;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Integration;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Public.Components;

/// <summary>
/// Embeddable CRUD component for a published form identified by <see cref="FormKey"/>.
/// Other modules can embed this in their pages without taking a dependency on the admin Blazor project.
/// </summary>
public partial class SufiDynamicCrudPage : SufiFormsPublicComponentBase
{
    [Parameter] public string FormKey { get; set; } = default!;
    [Parameter] public bool ShowHeader { get; set; } = true;
    [Parameter] public bool AllowCreate { get; set; } = true;
    [Parameter] public bool AllowEdit { get; set; } = true;
    [Parameter] public bool AllowDelete { get; set; } = false;

    [Inject] protected IFormDefinitionIntegrationService FormDefinitionIntegrationService { get; set; } = default!;
    [Inject] protected IFormRecordAppService FormRecordAppService { get; set; } = default!;

    private FormDefinitionDto? _definition;
    private List<FormRecordDto> _records = [];
    private int _pageIndex;
    private int _pageSize = 20;
    private long _totalCount;
    private bool _isLoading;
    private bool _isSaving;

    private bool _isCreateDialogOpen;
    private bool _isEditDialogOpen;
    private SbConfirmDialog? _deleteConfirm;

    private Dictionary<string, object?> _newValues = new();
    private Guid _createFormKey = Guid.NewGuid();
    private Dictionary<string, object?> _editValues = new();
    private Guid _editingId;
    private FormRecordDto? _pendingDelete;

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
        try
        {
            _definition = await FormDefinitionIntegrationService.FindByKeyAsync(FormKey);
            if (_definition == null)
            {
                return;
            }

            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    private async Task LoadAsync()
    {
        _isLoading = true;
        try
        {
            var result = await FormRecordAppService.QueryAsync(FormKey, new FormQueryInput
            {
                SkipCount = _pageIndex * _pageSize,
                MaxResultCount = _pageSize,
                SortDirection = "desc"
            });
            _records = result.Items.ToList();
            _totalCount = result.TotalCount;
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        return LoadAsync();
    }

    private Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
        return LoadAsync();
    }

    private Task OpenCreateDialogAsync()
    {
        ResetCreateForm();
        _isCreateDialogOpen = true;
        return Task.CompletedTask;
    }

    private Task CloseCreateDialogAsync()
    {
        _isCreateDialogOpen = false;
        ResetCreateForm();
        return Task.CompletedTask;
    }

    private Task CreateAsync()
        => CreateInternalAsync(stayOpen: false);

    private Task CreateAndNextAsync()
        => CreateInternalAsync(stayOpen: true);

    private async Task CreateInternalAsync(bool stayOpen)
    {
        _isSaving = true;
        try
        {
            await FormRecordAppService.CreateAsync(FormKey, new CreateUpdateFormRecordDto { Values = _newValues });
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();

            if (stayOpen)
            {
                ResetCreateForm();
            }
            else
            {
                _isCreateDialogOpen = false;
                ResetCreateForm();
            }
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _isSaving = false;
        }
    }

    private void ResetCreateForm()
    {
        _newValues = new();
        _createFormKey = Guid.NewGuid();
    }

    private Task OpenEditDialogAsync(FormRecordDto record)
    {
        _editingId = record.Id;
        _editValues = new Dictionary<string, object?>(record.Values);
        _isEditDialogOpen = true;
        return Task.CompletedTask;
    }

    private Task CloseEditDialogAsync()
    {
        _isEditDialogOpen = false;
        _editValues = new();
        _editingId = Guid.Empty;
        return Task.CompletedTask;
    }

    private async Task UpdateAsync()
    {
        _isSaving = true;
        try
        {
            await FormRecordAppService.UpdateAsync(_editingId, new CreateUpdateFormRecordDto { Values = _editValues });
            _isEditDialogOpen = false;
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _isSaving = false;
        }
    }

    private Task PromptDeleteAsync(FormRecordDto record)
    {
        _pendingDelete = record;
        _deleteConfirm?.Show();
        return Task.CompletedTask;
    }

    private Task CancelDeleteAsync()
    {
        _pendingDelete = null;
        return Task.CompletedTask;
    }

    private async Task DeleteConfirmedAsync()
    {
        if (_pendingDelete == null)
        {
            return;
        }

        _isSaving = true;
        try
        {
            await FormRecordAppService.DeleteAsync(_pendingDelete.Id);
            await Message.SuccessAsync(L["DeletedSuccessfully"]);
            await CancelDeleteAsync();
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _isSaving = false;
        }
    }

    private static bool IsLayoutType(FormFieldType fieldType)
    {
        return fieldType is FormFieldType.Section or FormFieldType.Divider
            or FormFieldType.HelpText or FormFieldType.PageBreak
            or FormFieldType.WizardStep or FormFieldType.Columns;
    }
}
