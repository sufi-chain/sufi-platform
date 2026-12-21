using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using SufiChain.SufiBlazor.Components.Overlays;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Permissions;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Pages;

public partial class FormDefinitionsPage : SufiFormsComponentBase
{
    [Inject] protected IFormDefinitionAppService FormDefinitionAppService { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;

    protected List<FormDefinitionListItemDto> Items { get; set; } = [];
    protected CreateUpdateFormDefinitionDto EditingEntity { get; set; } = new();
    protected FormDefinitionListItemDto? PendingDeleteItem { get; set; }

    private List<string> _editingTagScopes = new();
    protected string EditingItemKey { get; set; } = string.Empty;

    protected List<string> EditingTagScopes
    {
        get => _editingTagScopes;
        set
        {
            var incoming = value ?? new List<string>();
            var normalized = NormalizeTagScope(incoming);
            _editingTagScopes = incoming.SequenceEqual(normalized) ? incoming : normalized;
            EditingEntity.TagScope = JoinTagScope(_editingTagScopes);
        }
    }
    protected Guid EditingEntityId { get; set; }
    protected bool IsSaving { get; set; }
    protected bool IsEditDialogOpen { get; set; }
    private SbConfirmDialog? DeleteConfirmDialog;
    protected bool HasCreatePermission { get; set; }
    protected bool HasEditPermission { get; set; }
    protected bool HasDeletePermission { get; set; }
    protected bool HasPublishPermission { get; set; }
    protected bool IsImportDefinitionOpen { get; set; }

    protected int PageIndex { get; set; }
    protected int PageSize { get; set; } = 10;
    protected long TotalCount { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await SetPermissionsAsync();
        await LoadAsync();
    }

    protected virtual async Task SetPermissionsAsync()
    {
        HasCreatePermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Forms.Create);
        HasEditPermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Forms.Edit);
        HasDeletePermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Forms.Delete);
        HasPublishPermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Forms.Publish);
    }

    protected virtual async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var result = await FormDefinitionAppService.GetListAsync(new GetFormDefinitionsInput
            {
                SkipCount = PageIndex * PageSize,
                MaxResultCount = PageSize
            });

            Items = result.Items.ToList();
            TotalCount = result.TotalCount;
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

    protected virtual Task OnPageIndexChangedAsync(int pageIndex)
    {
        PageIndex = pageIndex;
        return LoadAsync();
    }

    protected virtual Task OnPageSizeChangedAsync(int pageSize)
    {
        PageSize = pageSize;
        PageIndex = 0;
        return LoadAsync();
    }

    protected virtual void NavigateToDesigner(FormDefinitionListItemDto item)
    {
        NavigationManager.NavigateTo($"/panel/admin/forms/designer/{item.Id}");
    }

    protected virtual void NavigateToRecords(FormDefinitionListItemDto item)
    {
        NavigationManager.NavigateTo($"/panel/forms/records/{item.Key}");
    }

    protected virtual void NavigateToCreate()
    {
        NavigationManager.NavigateTo("/panel/admin/forms/definitions/create");
    }

    protected virtual async Task ExportDefinitionAsync(FormDefinitionListItemDto item)
    {
        try
        {
            var definition = await FormDefinitionAppService.ExportDefinitionAsync(item.Id);
            var json = JsonSerializer.Serialize(definition, new JsonSerializerOptions { WriteIndented = true });
            var bytes = Encoding.UTF8.GetBytes(json);
            await JsRuntime.InvokeVoidAsync(
                "SufiBlazor.dataGrid.downloadFile",
                item.Key + ".json",
                Convert.ToBase64String(bytes),
                "application/json");
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected virtual async Task OnImportDefinitionFileAsync(InputFileChangeEventArgs args)
    {
        try
        {
            await using var stream = args.File.OpenReadStream(maxAllowedSize: 2 * 1024 * 1024);
            var input = await JsonSerializer.DeserializeAsync<CreateUpdateFormDefinitionDto>(
                stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (input == null)
            {
                await Message.ErrorAsync(L["Forms.ImportDefinitionInvalid"]);
                return;
            }

            var created = await FormDefinitionAppService.ImportDefinitionAsync(input);
            IsImportDefinitionOpen = false;
            await Notify.SuccessAsync(L["Forms.ImportDefinitionSucceeded"]);
            NavigationManager.NavigateTo($"/panel/admin/forms/designer/{created.Id}");
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected virtual async Task OpenEditDialogAsync(FormDefinitionListItemDto item)
    {
        var entity = await FormDefinitionAppService.GetAsync(item.Id);
        EditingEntityId = item.Id;
        EditingItemKey = item.Key;
        EditingEntity = new CreateUpdateFormDefinitionDto
        {
            Key = entity.Key,
            Name = entity.Name,
            DisplayName = entity.DisplayName,
            Description = entity.Description,
            TagScope = entity.TagScope,
            IsActive = entity.IsActive,
            AllowAnonymousPublic = entity.AllowAnonymousPublic,
            Fields = entity.Fields.Select(CreateUpdateFormFieldDto.From).ToList(),
            Pages = (entity.Pages ?? new List<FormPageDto>()).Select(CreateUpdateFormPageDto.From).ToList()
        };
        LoadEditingTagScopes(entity.TagScope);
        IsEditDialogOpen = true;
    }

    protected virtual Task CloseEditDialogAsync()
    {
        EditingEntity = new CreateUpdateFormDefinitionDto();
        _editingTagScopes = new List<string>();
        EditingEntityId = Guid.Empty;
        EditingItemKey = string.Empty;
        IsEditDialogOpen = false;
        return Task.CompletedTask;
    }

    protected virtual async Task UpdateAsync()
    {
        IsSaving = true;
        try
        {
            await FormDefinitionAppService.UpdateAsync(EditingEntityId, EditingEntity);
            IsEditDialogOpen = false;
            await Message.SuccessAsync(L["SavedSuccessfully"]);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected virtual async Task PublishAsync(FormDefinitionListItemDto item)
    {
        IsSaving = true;
        try
        {
            var updated = await FormDefinitionAppService.PublishAsync(item.Id);
            await Message.SuccessAsync(L["Forms.PublishedSuccessfully"]);
            await LoadAsync();
            ApplyPublishResult(updated);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected virtual async Task UnpublishAsync(FormDefinitionListItemDto item)
    {
        IsSaving = true;
        try
        {
            var updated = await FormDefinitionAppService.UnpublishAsync(item.Id);
            await Message.SuccessAsync(L["Forms.UnpublishedSuccessfully"]);
            await LoadAsync();
            ApplyPublishResult(updated);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected virtual async Task ArchiveAsync(FormDefinitionListItemDto item)
    {
        IsSaving = true;
        try
        {
            var updated = await FormDefinitionAppService.ArchiveAsync(item.Id);
            await Message.SuccessAsync(L["Forms.ArchivedSuccessfully"]);
            await LoadAsync();
            ApplyPublishResult(updated);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    /// <summary>
    /// The list reload can still return the row from before the command.
    /// The command result is the state the grid must show.
    /// </summary>
    protected virtual void ApplyPublishResult(FormDefinitionDto updated)
    {
        Items = Items.Select(row => row.Id == updated.Id ? CopyListItem(row, updated) : row).ToList();
    }

    private static FormDefinitionListItemDto CopyListItem(FormDefinitionListItemDto row, FormDefinitionDto updated) =>
        new()
        {
            Id = row.Id,
            Key = updated.Key,
            Name = updated.Name,
            DisplayName = updated.DisplayName,
            SchemaVersion = updated.SchemaVersion,
            PublishState = updated.PublishState,
            IsActive = updated.IsActive,
            FieldCount = updated.Fields?.Count ?? row.FieldCount
        };

    protected virtual Task PromptDeleteAsync(FormDefinitionListItemDto item)
    {
        PendingDeleteItem = item;
        DeleteConfirmDialog?.Show();
        return Task.CompletedTask;
    }

    protected virtual Task CancelDeleteAsync()
    {
        PendingDeleteItem = null;
        return Task.CompletedTask;
    }

    protected virtual async Task DeleteConfirmedAsync()
    {
        if (PendingDeleteItem == null)
        {
            return;
        }

        IsSaving = true;
        try
        {
            await FormDefinitionAppService.DeleteAsync(PendingDeleteItem.Id);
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
            IsSaving = false;
        }
    }

    private void LoadEditingTagScopes(string? scope)
    {
        _editingTagScopes = SplitTagScope(scope);
    }

    private static List<string> SplitTagScope(string? scope)
    {
        if (string.IsNullOrWhiteSpace(scope))
        {
            return new List<string>();
        }

        return NormalizeTagScope(new[] { scope });
    }

    private static List<string> NormalizeTagScope(IEnumerable<string> tags) =>
        tags
            .SelectMany(tag => (tag ?? string.Empty).Split(new[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            .Select(tag => tag.Trim())
            .Where(tag => tag.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static string? JoinTagScope(IReadOnlyList<string> tags) =>
        tags.Count == 0 ? null : string.Join(",", tags);
}
