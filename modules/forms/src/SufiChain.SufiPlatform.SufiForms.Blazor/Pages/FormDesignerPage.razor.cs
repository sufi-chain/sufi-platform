using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Pages;

public partial class FormDesignerPage : SufiFormsComponentBase
{
    [Parameter] public Guid DefinitionId { get; set; }

    [Inject] protected IFormDefinitionAppService FormDefinitionAppService { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    protected FormDefinitionDto? Definition { get; set; }
    protected List<CreateUpdateFormFieldDto> Fields { get; set; } = [];
    protected CreateUpdateFormFieldDto EditingField { get; set; } = new();
    protected bool IsEditingExistingField { get; set; }
    protected bool IsFieldDialogOpen { get; set; }
    protected bool IsSaving { get; set; }
    protected bool IsPublishing { get; set; }
    protected bool HasPublishPermission { get; set; }

    protected string PublicSubmitUrl =>
        NavigationManager.BaseUri.TrimEnd('/') + "/forms/" + Uri.EscapeDataString(Definition?.Key ?? string.Empty);

    protected FormFieldType[] AllFieldTypes { get; } = Enum.GetValues<FormFieldType>();

    protected string FieldDialogTitle => IsEditingExistingField
        ? L["Forms.EditField"]
        : L["Forms.AddField"];

    protected override async Task OnInitializedAsync()
    {
        HasPublishPermission = await AuthorizationService.IsGrantedAsync(SufiFormsPermissions.Forms.Publish);
        await LoadAsync();
    }

    protected virtual async Task LoadAsync()
    {
        try
        {
            ApplyDefinition(await FormDefinitionAppService.GetAsync(DefinitionId));
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected virtual async Task PublishAsync()
    {
        if (Definition == null || !HasPublishPermission || IsPublishing)
        {
            return;
        }

        IsPublishing = true;
        try
        {
            ApplyDefinition(await FormDefinitionAppService.PublishAsync(DefinitionId));
            await Message.SuccessAsync(L["Forms.PublishedSuccessfully"]);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsPublishing = false;
        }
    }

    protected virtual async Task UnpublishAsync()
    {
        if (Definition == null || !HasPublishPermission || IsPublishing)
        {
            return;
        }

        IsPublishing = true;
        try
        {
            ApplyDefinition(await FormDefinitionAppService.UnpublishAsync(DefinitionId));
            await Message.SuccessAsync(L["Forms.UnpublishedSuccessfully"]);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsPublishing = false;
        }
    }

    private void ApplyDefinition(FormDefinitionDto definition)
    {
        Definition = definition;
        Fields = definition.Fields.Select(CreateUpdateFormFieldDto.From).OrderBy(f => f.DisplayOrder).ToList();
        var name = string.IsNullOrWhiteSpace(definition.DisplayName) ? definition.Name : definition.DisplayName;
        PageLayout.Title = name;
        (PageLayout as IPageTrail).SetEntity(name);
    }

    protected virtual async Task SaveAsync()
    {
        if (Definition == null) return;

        IsSaving = true;
        try
        {
            var input = new CreateUpdateFormDefinitionDto
            {
                Key = Definition.Key,
                Name = Definition.Name,
                DisplayName = Definition.DisplayName,
                Description = Definition.Description,
                TagScope = Definition.TagScope,
                IsActive = Definition.IsActive,
                AllowAnonymousPublic = Definition.AllowAnonymousPublic,
                Fields = Fields,
                Pages = (Definition.Pages ?? new List<FormPageDto>()).Select(CreateUpdateFormPageDto.From).ToList()
            };

            ApplyDefinition(await FormDefinitionAppService.UpdateAsync(DefinitionId, input));

            await Message.SuccessAsync(L["SavedSuccessfully"]);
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

    protected virtual Task AddFieldDialogOpenAsync()
    {
        IsEditingExistingField = false;
        EditingField = new CreateUpdateFormFieldDto
        {
            FieldType = FormFieldType.Text,
            DisplayOrder = Fields.Count > 0 ? Fields.Max(f => f.DisplayOrder) + 1 : 0
        };
        IsFieldDialogOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task OpenEditFieldDialogAsync(CreateUpdateFormFieldDto field)
    {
        IsEditingExistingField = true;
        EditingField = new CreateUpdateFormFieldDto
        {
            Id = field.Id,
            Name = field.Name,
            FieldType = field.FieldType,
            DisplayName = field.DisplayName,
            DisplayNameKey = field.DisplayNameKey,
            IsRequired = field.IsRequired,
            IsIndexable = field.IsIndexable,
            DisplayOrder = field.DisplayOrder,
            OptionsJson = field.OptionsJson
        };
        IsFieldDialogOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task CloseFieldDialogAsync()
    {
        IsFieldDialogOpen = false;
        EditingField = new CreateUpdateFormFieldDto();
        return Task.CompletedTask;
    }

    protected virtual void MoveFieldUp(CreateUpdateFormFieldDto field)
    {
        var index = Fields.IndexOf(field);
        if (index <= 0) return;

        Fields.RemoveAt(index);
        Fields.Insert(index - 1, field);
        ReorderFields();
    }

    protected virtual void MoveFieldDown(CreateUpdateFormFieldDto field)
    {
        var index = Fields.IndexOf(field);
        if (index < 0 || index >= Fields.Count - 1) return;

        Fields.RemoveAt(index);
        Fields.Insert(index + 1, field);
        ReorderFields();
    }

    protected virtual void RemoveField(CreateUpdateFormFieldDto field)
    {
        Fields.Remove(field);
        ReorderFields();
    }

    private void ReorderFields()
    {
        for (var i = 0; i < Fields.Count; i++)
        {
            Fields[i].DisplayOrder = i;
        }
    }

    protected virtual string GetFieldTypeDisplayName(FormFieldType fieldType)
    {
        var key = $"Forms.FieldType.{fieldType}";
        var localized = L[key];
        return localized.ResourceNotFound ? fieldType.ToString() : localized.Value;
    }

    protected virtual Task OnFieldTypeChangedAsync(FormFieldType fieldType)
    {
        EditingField.FieldType = fieldType;
        // Keep OptionsJson; configurator reloads shape for the new type.
        return Task.CompletedTask;
    }

    protected virtual Task OnOptionsJsonChangedAsync(string? optionsJson)
    {
        EditingField.OptionsJson = optionsJson;
        return Task.CompletedTask;
    }

    protected virtual async Task SaveFieldAsync()
    {
        if (string.IsNullOrWhiteSpace(EditingField.Name))
        {
            await Message.ErrorAsync(L["Forms.FieldNameRequired"]);
            return;
        }

        if (string.IsNullOrWhiteSpace(EditingField.DisplayName))
        {
            await Message.ErrorAsync(L["Forms.DisplayNameRequired"]);
            return;
        }

        if (FormFieldOptionsJson.NeedsChoiceOptions(EditingField.FieldType))
        {
            var options = FormFieldOptionsJson.Parse(EditingField.OptionsJson);
            if (options.Options.Count == 0)
            {
                await Message.ErrorAsync(L["Forms.Options.ChoicesRequired"]);
                return;
            }
        }

        if (IsEditingExistingField)
        {
            var existing = Fields.FirstOrDefault(f => f.Name == EditingField.Name);
            if (existing != null)
            {
                existing.FieldType = EditingField.FieldType;
                existing.DisplayName = EditingField.DisplayName;
                existing.DisplayNameKey = EditingField.DisplayNameKey;
                existing.IsRequired = EditingField.IsRequired;
                existing.IsIndexable = EditingField.IsIndexable;
                existing.DisplayOrder = EditingField.DisplayOrder;
                existing.OptionsJson = EditingField.OptionsJson;
            }
        }
        else
        {
            if (Fields.Any(f => f.Name == EditingField.Name))
            {
                await Message.ErrorAsync(L["Forms.FieldNameAlreadyExists"]);
                return;
            }

            Fields.Add(EditingField);
        }

        ReorderFields();
        IsFieldDialogOpen = false;
        EditingField = new CreateUpdateFormFieldDto();
    }
}
