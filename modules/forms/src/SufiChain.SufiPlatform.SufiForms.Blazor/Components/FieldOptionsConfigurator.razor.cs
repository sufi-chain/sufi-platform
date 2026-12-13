using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Components;

public partial class FieldOptionsConfigurator : SufiFormsComponentBase
{
    private FormFieldType _loadedType;
    private string? _loadedJson;

    [Parameter] public FormFieldType FieldType { get; set; }
    [Parameter] public string? OptionsJson { get; set; }
    [Parameter] public EventCallback<string?> OptionsJsonChanged { get; set; }

    protected FormFieldOptionsDto Options { get; set; } = new();

    protected string MaxLengthText { get; set; } = string.Empty;
    protected string RowsText { get; set; } = string.Empty;
    protected string StepText { get; set; } = string.Empty;
    protected string MaxStarsText { get; set; } = string.Empty;
    protected string ColumnCountText { get; set; } = string.Empty;

    protected bool ShowChoiceOptions => FormFieldOptionsJson.NeedsChoiceOptions(FieldType);
    protected bool ShowNumericBounds => FormFieldOptionsJson.NeedsNumericBounds(FieldType);
    protected bool ShowTextConstraints => FormFieldOptionsJson.NeedsTextConstraints(FieldType);
    protected bool ShowRows => FormFieldOptionsJson.NeedsRows(FieldType);
    protected bool ShowLanguage => FieldType == FormFieldType.Code;
    protected bool ShowConsentLabel => FieldType is FormFieldType.Consent or FormFieldType.Checkbox
        or FormFieldType.Boolean or FormFieldType.Switch;
    protected bool ShowPlaceholder => FieldType is not (
        FormFieldType.Section or FormFieldType.Divider or FormFieldType.HelpText
        or FormFieldType.PageBreak or FormFieldType.WizardStep or FormFieldType.Columns
        or FormFieldType.Boolean or FormFieldType.Checkbox or FormFieldType.Switch
        or FormFieldType.Consent or FormFieldType.TriState);
    protected bool ShowHelpText => FieldType is not (
        FormFieldType.Section or FormFieldType.Divider or FormFieldType.PageBreak
        or FormFieldType.Columns or FormFieldType.HelpText or FormFieldType.WizardStep);

    protected bool ShowAnySection =>
        ShowChoiceOptions || ShowNumericBounds || ShowTextConstraints || ShowRows ||
        ShowLanguage || ShowConsentLabel || ShowPlaceholder || ShowHelpText ||
        FieldType is FormFieldType.Currency or FormFieldType.Percentage or FormFieldType.Rating
            or FormFieldType.CascadingSelect or FormFieldType.EntityLookup or FormFieldType.EntityLookups
            or FormFieldType.FormRecordLookup or FormFieldType.FormRecordLookups
            or FormFieldType.File or FormFieldType.Files or FormFieldType.Image or FormFieldType.Images
            or FormFieldType.Document or FormFieldType.Video or FormFieldType.Audio or FormFieldType.Signature
            or FormFieldType.HelpText or FormFieldType.Section or FormFieldType.WizardStep
            or FormFieldType.Columns
            or FormFieldType.Checkbox;

    protected override void OnParametersSet()
    {
        if (_loadedType == FieldType && _loadedJson == OptionsJson)
        {
            return;
        }

        var typeChanged = _loadedType != FieldType && _loadedJson != null;
        _loadedType = FieldType;
        _loadedJson = OptionsJson;
        Options = FormFieldOptionsJson.Parse(OptionsJson);
        SyncBoundTexts();

        if (ShowChoiceOptions && Options.Options.Count == 0)
        {
            Options.Options.Add(new FormFieldOptionItemDto());
            Options.Options.Add(new FormFieldOptionItemDto());
        }

        if (typeChanged)
        {
            // Field type changed in designer — clear incompatible leftover JSON by re-serializing current shape.
            _ = NotifyChangedAsync();
        }
    }

    private void SyncBoundTexts()
    {
        MaxLengthText = Options.MaxLength?.ToString() ?? string.Empty;
        RowsText = Options.Rows?.ToString() ?? string.Empty;
        StepText = Options.Step?.ToString() ?? string.Empty;
        MaxStarsText = Options.MaxStars?.ToString() ?? string.Empty;
        ColumnCountText = Options.ColumnCount?.ToString() ?? "2";
    }

    protected virtual async Task NotifyChangedAsync()
    {
        var json = FormFieldOptionsJson.Serialize(Options);
        _loadedJson = json;
        await OptionsJsonChanged.InvokeAsync(json);
    }

    protected virtual Task SetStringAsync(Action<FormFieldOptionsDto> assign, string? _)
    {
        assign(Options);
        return NotifyChangedAsync();
    }

    protected virtual async Task OnPercentageAsFractionChanged(bool value)
    {
        Options.PercentageAsFraction = value;
        await NotifyChangedAsync();
    }

    protected virtual async Task OnMaxLengthChanged(string value)
    {
        MaxLengthText = value ?? string.Empty;
        Options.MaxLength = int.TryParse(value, out var n) ? n : null;
        await NotifyChangedAsync();
    }

    protected virtual async Task OnRowsChanged(string value)
    {
        RowsText = value ?? string.Empty;
        Options.Rows = int.TryParse(value, out var n) ? n : null;
        await NotifyChangedAsync();
    }

    protected virtual async Task OnColumnCountChanged(string? value)
    {
        ColumnCountText = value ?? string.Empty;
        Options.ColumnCount = int.TryParse(value, out var count) ? Math.Clamp(count, 1, 4) : 2;
        await NotifyChangedAsync();
    }

    protected virtual Task OnMinValueChangedAsync(decimal value)
    {
        Options.Min = value;
        return NotifyChangedAsync();
    }

    protected virtual Task OnMaxValueChangedAsync(decimal value)
    {
        Options.Max = value;
        return NotifyChangedAsync();
    }

    protected virtual async Task OnStepChanged(string value)
    {
        StepText = value ?? string.Empty;
        Options.Step = decimal.TryParse(value, out var n) ? n : null;
        await NotifyChangedAsync();
    }

    protected virtual async Task OnMaxStarsChanged(string value)
    {
        MaxStarsText = value ?? string.Empty;
        Options.MaxStars = int.TryParse(value, out var n) ? n : null;
        await NotifyChangedAsync();
    }

    protected virtual async Task AddOptionAsync()
    {
        Options.Options.Add(new FormFieldOptionItemDto());
        await NotifyChangedAsync();
    }

    protected virtual async Task RemoveOptionAsync(int index)
    {
        if (index < 0 || index >= Options.Options.Count)
        {
            return;
        }

        Options.Options.RemoveAt(index);
        await NotifyChangedAsync();
    }

    protected virtual async Task OnOptionKeyChangedAsync(int index, string? value)
    {
        if (index < 0 || index >= Options.Options.Count)
        {
            return;
        }

        Options.Options[index].Key = value ?? string.Empty;
        await NotifyChangedAsync();
    }

    protected virtual async Task OnOptionLabelChangedAsync(int index, string? value)
    {
        if (index < 0 || index >= Options.Options.Count)
        {
            return;
        }

        Options.Options[index].Label = value ?? string.Empty;
        await NotifyChangedAsync();
    }

    protected virtual async Task OnOptionColorChangedAsync(int index, string? value)
    {
        if (index < 0 || index >= Options.Options.Count)
        {
            return;
        }

        Options.Options[index].Color = value;
        await NotifyChangedAsync();
    }
}
