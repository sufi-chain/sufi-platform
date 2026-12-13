using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Components;

public partial class FormManualCreateWizard : SufiFormsComponentBase
{
    [Inject] protected IFormDefinitionAppService Definitions { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;
    [Parameter] public EventCallback<FormDefinitionDto> Created { get; set; }

    protected CreateUpdateFormDefinitionDto Model { get; } = new();
    private List<string> _tagScopes = new();

    protected List<string> TagScopes
    {
        get => _tagScopes;
        set
        {
            var incoming = value ?? new List<string>();
            var normalized = NormalizeTagScope(incoming);
            _tagScopes = incoming.SequenceEqual(normalized) ? incoming : normalized;
            Model.TagScope = JoinTagScope(_tagScopes);
        }
    }
    protected FormDefinitionDto? CreatedForm { get; set; }
    protected int Step { get; set; }
    protected bool Busy => IsOperationLoading("create-form");
    protected FormFieldType[] AllFieldTypes { get; } = Enum.GetValues<FormFieldType>();

    protected void Back() { if (!Busy && CreatedForm == null) Step = 0; }
    protected Task OnStepChangedAsync(int step)
    {
        if (step == 0) Back();
        return Task.CompletedTask;
    }

    protected async Task NextAsync()
    {
        if (!Busy && CreatedForm == null && await ValidateAsync(Model)) Step = 1;
    }

    protected void AddField()
    {
        if (!Busy && CreatedForm == null)
            Model.Fields.Add(new CreateUpdateFormFieldDto { FieldType = FormFieldType.Text });
    }

    protected void RemoveField(CreateUpdateFormFieldDto field)
    {
        if (!Busy && CreatedForm == null) Model.Fields.Remove(field);
    }

    protected void MoveField(CreateUpdateFormFieldDto field, int offset)
    {
        if (Busy || CreatedForm != null) return;
        var index = Model.Fields.IndexOf(field);
        var target = index + offset;
        if (index < 0 || target < 0 || target >= Model.Fields.Count) return;
        Model.Fields.RemoveAt(index);
        Model.Fields.Insert(target, field);
    }

    protected void ChangeFieldType(CreateUpdateFormFieldDto field, FormFieldType type)
    {
        if (Busy || CreatedForm != null || field.FieldType == type) return;
        field.FieldType = type;
        field.OptionsJson = null;
    }

    private async Task<bool> ValidateAsync(object model)
    {
        if (Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true))
            return true;
        await Message.ErrorAsync(L["Forms.Creator.InvalidDetails"]);
        return false;
    }

    protected async Task SaveAsync()
    {
        if (Busy || CreatedForm != null) return;
        if (!await ValidateAsync(Model)) { Step = 0; return; }
        foreach (var field in Model.Fields)
        {
            if (!await ValidateAsync(field)) return;
            field.Name = field.Name.Trim();
            if (FormFieldOptionsJson.NeedsChoiceOptions(field.FieldType)
                && FormFieldOptionsJson.Parse(field.OptionsJson).Options.Count == 0)
            {
                await Message.ErrorAsync(L["Forms.Options.ChoicesRequired"]);
                return;
            }
        }
        if (Model.Fields.GroupBy(field => field.Name, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
        {
            await Message.ErrorAsync(L["Forms.FieldNameAlreadyExists"]);
            return;
        }
        for (var i = 0; i < Model.Fields.Count; i++) Model.Fields[i].DisplayOrder = i;
        await ExecuteWithLoadingAsync(async () =>
        {
            CreatedForm = await Definitions.CreateAsync(Model);
        }, "create-form");
        if (CreatedForm != null) await Created.InvokeAsync(CreatedForm);
    }

    protected void OpenDesigner()
    {
        if (CreatedForm != null) Navigation.NavigateTo($"/panel/admin/forms/designer/{CreatedForm.Id}");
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
