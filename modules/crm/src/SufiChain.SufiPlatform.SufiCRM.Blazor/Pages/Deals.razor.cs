using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Builder;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;

namespace SufiChain.SufiPlatform.SufiCRM.Pages;

public partial class Deals : CrmDealComponentBase
{
    [Inject] protected IDealAppService DealAppService { get; set; } = default!;
    [Inject] protected IPipelineAppService PipelineAppService { get; set; } = default!;
    [Inject] protected ICompanyAppService CompanyAppService { get; set; } = default!;
    [Inject] protected IContactAppService ContactAppService { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private List<PipelineDto> _pipelines = new();
    private List<StageDto> _stages = new();
    private List<CompanyDto> _companies = new();
    private List<ContactDto> _contacts = new();
    private DealBoardDto? _board;
    private string _pipelineId = string.Empty;
    private string _stageId = string.Empty;
    private string? _amountText;
    private bool _editorOpen;
    private bool _moveOpen;
    private Guid? _moveDealId;
    private string _moveStageId = string.Empty;
    private Guid? _pendingDealId;
    private bool _canMoveDeals;
    private DealStatus _boardStatus = DealStatus.Open;
    private string? _keyword;
    private static readonly string[] ColumnColors = ["#38bdf8", "#a78bfa", "#34d399", "#f59e0b", "#f472b6", "#94a3b8"];
    private CreateUpdateDealDto _model = new();
    private readonly SbDragSession _dragSession = new();
    private static readonly string[] _dealDragTypes = ["crm-deal"];
    private bool _loaded;

    private string EmptyBoardKey => _boardStatus switch
    {
        DealStatus.Won => "NoWonDeals",
        DealStatus.Lost => "NoLostDeals",
        _ => "NoDeals"
    };

    /// <summary>
    /// CRM-18: load in OnInitializedAsync so prerender/interactive does not leave NoPipeline
    /// when OnAfterRenderAsync(firstRender) never fires again.
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        await EnsureLoadedAsync();
    }

    private async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        await ExecuteWithLoadingAsync(LoadAsync);
    }

    protected virtual async Task LoadAsync()
    {
        var result = await PipelineAppService.GetListAsync(new GetPipelinesInput { MaxResultCount = 50, SkipCount = 0 });
        _pipelines = result.Items.ToList();
        if (_pipelines.Count == 0)
        {
            _board = null;
            return;
        }

        if (!Guid.TryParse(_pipelineId, out _))
        {
            var selected = _pipelines.FirstOrDefault(x => x.IsDefault) ?? _pipelines[0];
            _pipelineId = selected.Id.ToString();
        }

        await LoadBoardAsync();
    }

    protected virtual async Task OnPipelineChangedAsync(string? value)
    {
        _pipelineId = value ?? string.Empty;
        await ExecuteWithLoadingAsync(LoadBoardAsync);
    }

    protected virtual async Task OnStatusChangedAsync(DealStatus status)
    {
        _boardStatus = status;
        await ExecuteWithLoadingAsync(LoadBoardAsync);
    }

    protected virtual async Task LoadBoardAsync()
    {
        if (!Guid.TryParse(_pipelineId, out var pipelineId))
        {
            _board = null;
            return;
        }

        var pipeline = _pipelines.FirstOrDefault(x => x.Id == pipelineId);
        _stages = pipeline?.Stages ?? new List<StageDto>();
        _stageId = _stages.FirstOrDefault()?.Id.ToString() ?? string.Empty;
        _canMoveDeals = await IsGrantedAsync(CrmDealPermissions.Deals.Edit);
        _contacts = await CrmContactPicker.LoadAsync(ContactAppService, IsGrantedAsync);

        if (_boardStatus == DealStatus.Open)
        {
            _board = await DealAppService.GetBoardAsync(pipelineId);
            return;
        }

        var detail = await PipelineAppService.GetAsync(pipelineId);
        _stages = detail.Stages.OrderBy(stage => stage.SortOrder).ToList();
        _stageId = _stages.FirstOrDefault()?.Id.ToString() ?? string.Empty;
        var listed = await DealAppService.GetListAsync(new GetDealsInput
        {
            PipelineId = pipelineId,
            Status = _boardStatus,
            MaxResultCount = LimitedResultRequestDto.MaxMaxResultCount,
            SkipCount = 0
        });
        _board = new DealBoardDto
        {
            PipelineId = detail.Id,
            PipelineName = detail.Name,
            Columns = _stages.Select(stage => new DealBoardColumnDto
            {
                StageId = stage.Id,
                StageName = stage.Name,
                SortOrder = stage.SortOrder,
                Deals = listed.Items.Where(deal => deal.StageId == stage.Id).ToList()
            }).ToList()
        };
    }

    protected virtual async Task OnDealDroppedAsync(Guid stageId, SbDropEventArgs args)
    {
        if (!_canMoveDeals)
        {
            return;
        }

        if (!TryParseDealId(args.Data, out var dealId))
        {
            await Message.ErrorAsync(L["DealDropFailed"]);
            return;
        }

        await MoveDealAsync(dealId, stageId);
    }

    protected virtual Task OnDealDropRejectedAsync()
    {
        return Message.ErrorAsync(L["DealDropFailed"]);
    }

    public static bool TryParseDealId(object? data, out Guid dealId)
    {
        switch (data)
        {
            case Guid guid:
                dealId = guid;
                return true;
            case string text when Guid.TryParse(text, out dealId):
                return true;
            default:
                dealId = default;
                return data is not null && Guid.TryParse(data.ToString(), out dealId);
        }
    }

    protected virtual async Task OpenCreateAsync()
    {
        _model = new CreateUpdateDealDto();
        _amountText = null;
        await ExecuteWithLoadingAsync(async () =>
        {
            _companies = await CrmCompanyPicker.LoadAsync(CompanyAppService, IsGrantedAsync);
            _contacts = await CrmContactPicker.LoadAsync(ContactAppService, IsGrantedAsync);
            _editorOpen = true;
        });
    }

    protected virtual async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(_model.Title) || !Guid.TryParse(_pipelineId, out var pipelineId) || !Guid.TryParse(_stageId, out var stageId))
        {
            return;
        }

        _model.PipelineId = pipelineId;
        _model.StageId = stageId;
        _model.Status = DealStatus.Open;
        _model.Amount = decimal.TryParse(_amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ? amount : null;
        await ExecuteWithLoadingAsync(async () =>
        {
            await DealAppService.CreateAsync(_model);
            await CloseEditorAsync();
            await LoadBoardAsync();
        });
    }

    protected virtual async Task SetDealStatusAsync(DealDto deal, DealStatus status)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await DealAppService.UpdateAsync(deal.Id, new CreateUpdateDealDto
            {
                Title = deal.Title,
                CompanyId = deal.CompanyId,
                ContactId = deal.ContactId,
                PipelineId = deal.PipelineId,
                StageId = deal.StageId,
                Amount = deal.Amount,
                Currency = deal.Currency,
                Status = status
            });
            await LoadBoardAsync();
        });
    }

    protected virtual void OpenMove(DealDto deal)
    {
        _moveDealId = deal.Id;
        _moveStageId = deal.StageId.ToString();
        _moveOpen = true;
    }

    protected virtual async Task ApplyMoveAsync()
    {
        if (_moveDealId is null || !Guid.TryParse(_moveStageId, out var stageId))
        {
            return;
        }

        var dealId = _moveDealId.Value;
        await CloseMoveAsync();
        await MoveDealAsync(dealId, stageId);
    }

    protected virtual async Task MoveDealAsync(Guid dealId, Guid stageId)
    {
        var deal = _board?.Columns.SelectMany(column => column.Deals).FirstOrDefault(item => item.Id == dealId);
        if (deal is null || deal.StageId == stageId)
        {
            return;
        }

        _pendingDealId = dealId;
        try
        {
            await ExecuteWithLoadingAsync(async () =>
            {
                await DealAppService.MoveToStageAsync(dealId, new MoveDealStageInput { StageId = stageId });
                await LoadBoardAsync();
            });
        }
        finally
        {
            _pendingDealId = null;
        }
    }

    protected virtual void OpenDeal(Guid id)
    {
        NavigationManager.NavigateTo($"/panel/crm/deals/{id}");
    }

    protected virtual string? ContactName(Guid? contactId)
    {
        if (contactId is null)
        {
            return null;
        }

        return _contacts.FirstOrDefault(contact => contact.Id == contactId.Value)?.DisplayName;
    }

    protected virtual List<DealDto> VisibleDeals(DealBoardColumnDto column)
    {
        if (string.IsNullOrWhiteSpace(_keyword))
        {
            return column.Deals;
        }

        return column.Deals.Where(deal =>
                deal.Title.Contains(_keyword, StringComparison.OrdinalIgnoreCase)
                || (deal.CompanyName?.Contains(_keyword, StringComparison.OrdinalIgnoreCase) ?? false)
                || (ContactName(deal.ContactId)?.Contains(_keyword, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();
    }

    protected virtual string ColumnColor(int index) => ColumnColors[index % ColumnColors.Length];

    protected virtual string StatusClass(DealStatus status) =>
        _boardStatus == status ? "crm-status__tab--on" : string.Empty;

    protected virtual string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return string.Empty;
        }

        return parts.Length == 1
            ? parts[0][..1]
            : string.Concat(parts[0][..1], parts[^1][..1]);
    }

    protected virtual string FormatMoney(decimal? amount, string? currency) =>
        CrmMoney.Format(amount, currency, key => L[key]);

    protected virtual Task OnEditorOpenChangedAsync(bool open)
    {
        _editorOpen = open;
        return Task.CompletedTask;
    }

    protected virtual Task CloseEditorAsync()
    {
        _editorOpen = false;
        return Task.CompletedTask;
    }

    protected virtual Task OnMoveOpenChangedAsync(bool open)
    {
        _moveOpen = open;
        return Task.CompletedTask;
    }

    protected virtual Task CloseMoveAsync()
    {
        _moveOpen = false;
        _moveDealId = null;
        return Task.CompletedTask;
    }
}
