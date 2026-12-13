using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Components;

public partial class FormPickerList
{
    private const int AutoSearchThreshold = 6;

    private string _searchText = string.Empty;

    [Parameter]
    public IReadOnlyList<FormDefinitionListItemDto> Forms { get; set; } = [];

    [Parameter]
    public string? SelectedKey { get; set; }

    [Parameter]
    public EventCallback<FormDefinitionListItemDto> OnFormSelected { get; set; }

    /// <summary>
    /// When null, search shows automatically once the form count exceeds the threshold.
    /// </summary>
    [Parameter]
    public bool? ShowSearch { get; set; }

    [Parameter]
    public bool Compact { get; set; }

    [Parameter]
    public string? Class { get; set; }

    protected string SearchText
    {
        get => _searchText;
        set
        {
            if (string.Equals(_searchText, value, StringComparison.Ordinal))
            {
                return;
            }

            _searchText = value ?? string.Empty;
        }
    }

    protected bool ShouldShowSearch
        => ShowSearch ?? Forms.Count > AutoSearchThreshold;

    protected IReadOnlyList<FormDefinitionListItemDto> FilteredForms
    {
        get
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                return Forms;
            }

            var query = SearchText.Trim();
            return Forms
                .Where(form =>
                    ContainsIgnoreCase(form.DisplayName, query) ||
                    ContainsIgnoreCase(form.Name, query) ||
                    ContainsIgnoreCase(form.Key, query))
                .ToList();
        }
    }

    protected string RootCssClass
    {
        get
        {
            var classes = new List<string> { "forms-picker" };
            if (Compact)
            {
                classes.Add("forms-picker--compact");
            }

            if (!string.IsNullOrWhiteSpace(Class))
            {
                classes.Add(Class);
            }

            return string.Join(' ', classes);
        }
    }

    protected virtual string GetItemCssClass(bool isSelected)
    {
        var classes = new List<string> { "forms-picker__item" };
        if (isSelected)
        {
            classes.Add("forms-picker__item--selected");
        }

        return string.Join(' ', classes);
    }

    protected virtual string GetFormTitle(FormDefinitionListItemDto form)
    {
        if (!string.IsNullOrWhiteSpace(form.DisplayName))
        {
            return form.DisplayName;
        }

        if (!string.IsNullOrWhiteSpace(form.Name))
        {
            return form.Name;
        }

        return form.Key;
    }

    protected virtual async Task SelectAsync(FormDefinitionListItemDto form)
    {
        if (OnFormSelected.HasDelegate)
        {
            await OnFormSelected.InvokeAsync(form);
        }
    }

    private static bool ContainsIgnoreCase(string? source, string value)
        => !string.IsNullOrWhiteSpace(source) &&
           source.Contains(value, StringComparison.OrdinalIgnoreCase);
}
