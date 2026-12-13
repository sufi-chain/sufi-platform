using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;

namespace SufiChain.SufiPlatform.SufiCRM.Pages;

public partial class DealDetail : CrmDealComponentBase
{
    [Parameter] public Guid DealId { get; set; }
    [Inject] protected IDealAppService DealAppService { get; set; } = default!;
    [Inject] protected IPipelineAppService PipelineAppService { get; set; } = default!;
    [Inject] protected IActivityAppService ActivityAppService { get; set; } = default!;
    [Inject] protected ICompanyAppService CompanyAppService { get; set; } = default!;
    [Inject] protected IContactAppService ContactAppService { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private DealDto? _deal;
    private CreateUpdateDealDto _model = new();
    private List<CompanyDto> _companies = new();
    private List<ContactDto> _contacts = new();
    private string? _amountText;
    private string _status = DealStatus.Open.ToString();
    private string _stageId = string.Empty;
    private List<StageDto> _stages = new();
    private List<ActivityDto> _activities = new();
    private CreateUpdateActivityDto _activity = new();
    private string _activitySubject = string.Empty;
    private string _activityBody = string.Empty;
    private string _activityType = ActivityType.Note.ToString();
    private SbTextField<string>? _activitySubjectField;
    private SbTextField<string>? _activityBodyField;
    private bool _canCreateActivity;
    private bool _canEditDeal;
    private bool _activityComposerOpen;
    private static readonly string[] StageColors = ["#38bdf8", "#a78bfa", "#34d399", "#f59e0b", "#f472b6", "#94a3b8"];

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        _canCreateActivity = await IsGrantedAsync(CrmDealPermissions.Activities.Create);
        _canEditDeal = await IsGrantedAsync(CrmDealPermissions.Deals.Edit);
        await ExecuteWithLoadingAsync(LoadAsync);
    }

    protected virtual async Task LoadAsync()
    {
        _deal = await DealAppService.GetAsync(DealId);
        _model = new CreateUpdateDealDto
        {
            Title = _deal.Title,
            CompanyId = _deal.CompanyId,
            ContactId = _deal.ContactId,
            PipelineId = _deal.PipelineId,
            StageId = _deal.StageId,
            Amount = _deal.Amount,
            Currency = _deal.Currency,
            Status = _deal.Status
        };
        _amountText = _deal.Amount?.ToString(CultureInfo.InvariantCulture);
        _status = _deal.Status.ToString();
        _stageId = _deal.StageId.ToString();
        var pipeline = await PipelineAppService.GetAsync(_deal.PipelineId);
        _stages = pipeline.Stages;
        var activities = await ActivityAppService.GetListAsync(new GetActivitiesInput
        {
            DealId = DealId,
            MaxResultCount = 50,
            SkipCount = 0
        });
        _activities = activities.Items.ToList();
        _activityComposerOpen = _activities.Count == 0;
        _contacts = await CrmContactPicker.LoadAsync(ContactAppService, IsGrantedAsync);
        _companies = await CrmCompanyPicker.LoadAsync(
            CompanyAppService,
            IsGrantedAsync,
            _deal.CompanyId is Guid companyId && !string.IsNullOrWhiteSpace(_deal.CompanyName)
                ? new CompanyDto { Id = companyId, Name = _deal.CompanyName }
                : null);
    }

    protected virtual async Task SaveAsync()
    {
        if (_deal is null || string.IsNullOrWhiteSpace(_model.Title))
        {
            return;
        }

        _model.Amount = decimal.TryParse(_amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ? amount : null;
        if (Enum.TryParse<DealStatus>(_status, out var status))
        {
            _model.Status = status;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await DealAppService.UpdateAsync(DealId, _model);
            await LoadAsync();
        });
    }

    protected virtual async Task SetStatusAsync(DealStatus status)
    {
        if (string.Equals(_status, status.ToString(), StringComparison.Ordinal))
        {
            return;
        }

        _status = status.ToString();
        await SaveAsync();
    }

    protected virtual void SelectActivityType(string typeName)
    {
        _activityType = typeName;
    }

    protected virtual string StatusClass(DealStatus status) =>
        string.Equals(_status, status.ToString(), StringComparison.Ordinal) ? "crm-status__tab--on" : string.Empty;

    protected virtual string StageClass(int index)
    {
        var current = _stages.FindIndex(stage => stage.Id.ToString() == _stageId);
        if (index == current)
        {
            return "crm-stage--current";
        }

        return current >= 0 && index < current ? "crm-stage--done" : string.Empty;
    }

    protected virtual string StageStyle(int index) =>
        $"--crm-stage:{StageColors[index % StageColors.Length]}";

    protected virtual async Task OnStageChangedAsync(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value == _stageId)
        {
            return;
        }

        _stageId = value;
        await MoveAsync();
    }

    protected virtual async Task MoveAsync()
    {
        if (!Guid.TryParse(_stageId, out var stageId) || _deal is null || _deal.StageId == stageId)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await DealAppService.MoveToStageAsync(DealId, new MoveDealStageInput { StageId = stageId });
            await LoadAsync();
        });
    }

    protected virtual void OpenActivityComposer()
    {
        _activityComposerOpen = true;
    }

    protected virtual string ContactName(Guid? contactId)
    {
        if (contactId is null)
        {
            return L["NoContact"];
        }

        return _contacts.FirstOrDefault(contact => contact.Id == contactId.Value)?.DisplayName ?? L["NoContact"];
    }

    protected virtual async Task AddActivityAsync()
    {
        if (_activitySubjectField is not null)
        {
            _activitySubject = await _activitySubjectField.GetCommittedValueAsync() ?? string.Empty;
        }

        if (_activityBodyField is not null)
        {
            _activityBody = await _activityBodyField.GetCommittedValueAsync() ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(_activitySubject))
        {
            return;
        }

        _activity.Subject = _activitySubject;
        _activity.Body = string.IsNullOrWhiteSpace(_activityBody) ? null : _activityBody;
        _activity.DealId = DealId;
        _activity.CompanyId = _deal?.CompanyId;
        _activity.ContactId = _deal?.ContactId;
        _activity.Type = Enum.TryParse<ActivityType>(_activityType, out var type) ? type : ActivityType.Note;
        await ExecuteWithLoadingAsync(async () =>
        {
            await ActivityAppService.CreateAsync(_activity);
            _activity = new CreateUpdateActivityDto();
            _activitySubject = string.Empty;
            _activityBody = string.Empty;
            await LoadAsync();
        });
    }

    protected virtual async Task DeleteAsync()
    {
        if (!await Message.ConfirmAsync(L["ConfirmDeleteDeal"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await DealAppService.DeleteAsync(DealId);
            NavigationManager.NavigateTo("/panel/crm/deals");
        });
    }

    protected virtual void BackAsync()
    {
        NavigationManager.NavigateTo("/panel/crm/deals");
    }
}
