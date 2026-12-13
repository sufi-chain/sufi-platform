using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class BoardCardLayoutEditor
{
    [Parameter] public Guid LayoutId { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private ITicketBoardCardLayoutAppService Layouts => LazyGetRequiredService(ref _layouts);
    private ITicketBoardCardLayoutAppService? _layouts;

    private TicketBoardCardLayoutDto? _layout;
    private string _mode = nameof(TicketBoardCardLayoutMode.Detailed);
    private string _customKey = string.Empty;
    private List<CardFieldRow> _rows = [];
    private List<TicketCardCustomFieldDefinitionDto> _customOptions = [];
    private readonly TicketBoardCardModelDto _preview = new()
    {
        Key = "HD-1042",
        Title = "Sample card",
        TypeName = "Task",
        Priority = TicketPriority.High,
        AssigneeName = "Ada Lovelace",
        DueDate = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc),
        Labels = ["billing", "vip"],
        EstimatePoints = 3,
        RemainingEstimateMinutes = 90,
        SlaStatus = TicketSlaStatus.AtRisk,
        SlaDueAt = new DateTime(2026, 12, 12, 15, 0, 0, DateTimeKind.Utc)
    };

    protected override async Task OnParametersSetAsync()
    {
        PageLayout.Title = L["Menu:TicketingBoardCardLayout"];
        _layout = await Layouts.GetAsync(LayoutId);
        _mode = _layout.Mode.ToString();
        _rows = _layout.Fields.OrderBy(field => field.SortOrder).Select(field => new CardFieldRow
        {
            FieldKey = field.FieldKey,
            Source = field.Source,
            IsVisible = field.IsVisible,
            Label = FieldLabel(field)
        }).ToList();
        _customOptions = _layout.AvailableCustomFields
            .Where(field => _rows.All(row => !string.Equals(row.FieldKey, field.Key, StringComparison.Ordinal)))
            .ToList();
        _customKey = _customOptions.FirstOrDefault()?.Key ?? string.Empty;
        (PageLayout as IPageTrail).SetTail(
            new BreadcrumbItem(L["Menu:TicketingBoardCardLayout"], "/panel/admin/helpdesk/ticketing/board-card-layout"),
            new BreadcrumbItem(_layout.DisplayName));
    }

    private string FieldLabel(TicketBoardCardFieldDto field)
    {
        if (field.Source == TicketBoardCardFieldSource.Custom)
        {
            return _layout?.AvailableCustomFields.FirstOrDefault(item => item.Key == field.FieldKey)?.DisplayName ?? field.FieldKey;
        }

        return L[TicketBoardCardFieldKeys.LocalizationKey(field.FieldKey)];
    }

    private void Move(CardFieldRow row, int direction)
    {
        var index = _rows.IndexOf(row);
        var target = index + direction;
        if (index < 0 || target < 0 || target >= _rows.Count)
        {
            return;
        }

        (_rows[index], _rows[target]) = (_rows[target], _rows[index]);
    }

    private void AddCustomAsync()
    {
        if (string.IsNullOrWhiteSpace(_customKey) || _rows.Any(row => string.Equals(row.FieldKey, _customKey, StringComparison.Ordinal)))
        {
            return;
        }

        var definition = _customOptions.FirstOrDefault(item => item.Key == _customKey);
        if (definition == null)
        {
            return;
        }

        _rows.Add(new CardFieldRow
        {
            FieldKey = definition.Key,
            Source = TicketBoardCardFieldSource.Custom,
            IsVisible = true,
            Label = definition.DisplayName
        });
        _customOptions.Remove(definition);
        _customKey = _customOptions.FirstOrDefault()?.Key ?? string.Empty;
    }

    private TicketBoardCardLayoutDto PreviewLayout() => new()
    {
        DisplayName = _layout?.DisplayName ?? string.Empty,
        Mode = Enum.TryParse<TicketBoardCardLayoutMode>(_mode, out var mode) ? mode : TicketBoardCardLayoutMode.Detailed,
        Fields = _rows.Select((row, index) => new TicketBoardCardFieldDto
        {
            FieldKey = row.FieldKey,
            Source = row.Source,
            SortOrder = index,
            IsVisible = row.IsVisible
        }).ToList()
    };

    private async Task SaveAsync()
    {
        if (_layout == null)
        {
            return;
        }

        var mode = Enum.TryParse<TicketBoardCardLayoutMode>(_mode, out var parsed) ? parsed : TicketBoardCardLayoutMode.Detailed;
        _layout = await Layouts.UpdateAsync(LayoutId, new UpdateTicketBoardCardLayoutInput
        {
            DisplayName = _layout.DisplayName,
            Mode = mode,
            Fields = _rows.Select((row, index) => new TicketBoardCardFieldInput
            {
                FieldKey = row.FieldKey,
                Source = row.Source,
                SortOrder = index,
                IsVisible = row.IsVisible
            }).ToList()
        });
        (PageLayout as IPageTrail).SetTail(
            new BreadcrumbItem(L["Menu:TicketingBoardCardLayout"], "/panel/admin/helpdesk/ticketing/board-card-layout"),
            new BreadcrumbItem(_layout.DisplayName));
        await Message.SuccessAsync(L["Ticketing:CardLayoutSaved"]);
    }

    private sealed class CardFieldRow
    {
        public string FieldKey { get; set; } = string.Empty;

        public TicketBoardCardFieldSource Source { get; set; }

        public bool IsVisible { get; set; }

        public string Label { get; set; } = string.Empty;
    }
}
