using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Permissions;

namespace SufiChain.SufiPlatform.SufiCRM.Pages;

public partial class Activities : CrmDealComponentBase
{
    [Inject] protected IActivityAppService ActivityAppService { get; set; } = default!;
    [Inject] protected ICompanyAppService CompanyAppService { get; set; } = default!;
    [Inject] protected IContactAppService ContactAppService { get; set; } = default!;
    [Inject] protected IDealAppService DealAppService { get; set; } = default!;

    private List<ActivityDto> _activities = new();
    private List<CompanyDto> _companies = new();
    private List<ContactDto> _contacts = new();
    private List<DealDto> _deals = new();
    private CreateUpdateActivityDto _model = new();
    private string _subject = string.Empty;
    private string _body = string.Empty;
    private string _type = ActivityType.Note.ToString();
    private Guid? _companyId;
    private Guid? _contactId;
    private Guid? _dealId;
    private bool _editorOpen;
    private SbTextField<string>? _subjectField;
    private SbTextField<string>? _bodyField;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender)
        {
            await ExecuteWithLoadingAsync(LoadAsync);
        }
    }

    protected virtual async Task LoadAsync()
    {
        var result = await ActivityAppService.GetListAsync(new GetActivitiesInput { MaxResultCount = 50, SkipCount = 0 });
        _activities = result.Items.ToList();
        _companies = await CrmCompanyPicker.LoadAsync(CompanyAppService, IsGrantedAsync);
        _contacts = await CrmContactPicker.LoadAsync(ContactAppService, IsGrantedAsync);
        if (await IsGrantedAsync(CrmDealPermissions.Deals.Default))
        {
            var deals = await DealAppService.GetListAsync(new GetDealsInput
            {
                MaxResultCount = LimitedResultRequestDto.MaxMaxResultCount,
                SkipCount = 0
            });
            _deals = deals.Items.ToList();
        }
    }

    protected virtual Task OpenCreateAsync()
    {
        _model = new CreateUpdateActivityDto();
        _subject = string.Empty;
        _body = string.Empty;
        _type = ActivityType.Note.ToString();
        _companyId = null;
        _contactId = null;
        _dealId = null;
        _editorOpen = true;
        return Task.CompletedTask;
    }

    protected virtual async Task SaveAsync()
    {
        if (_subjectField is not null)
        {
            _subject = await _subjectField.GetCommittedValueAsync() ?? string.Empty;
        }

        if (_bodyField is not null)
        {
            _body = await _bodyField.GetCommittedValueAsync() ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(_subject))
        {
            return;
        }

        _model.Subject = _subject;
        _model.Body = string.IsNullOrWhiteSpace(_body) ? null : _body;
        _model.Type = Enum.TryParse<ActivityType>(_type, out var type) ? type : ActivityType.Note;
        _model.CompanyId = _companyId;
        _model.ContactId = _contactId;
        _model.DealId = _dealId;
        await ExecuteWithLoadingAsync(async () =>
        {
            await ActivityAppService.CreateAsync(_model);
            await CloseEditorAsync();
            await LoadAsync();
        });
    }

    protected virtual string DealName(Guid dealId) =>
        _deals.FirstOrDefault(deal => deal.Id == dealId)?.Title ?? dealId.ToString();

    protected virtual string CompanyName(Guid companyId) =>
        _companies.FirstOrDefault(company => company.Id == companyId)?.Name ?? companyId.ToString();

    protected virtual string ContactName(Guid contactId) =>
        _contacts.FirstOrDefault(contact => contact.Id == contactId)?.DisplayName ?? contactId.ToString();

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
}
