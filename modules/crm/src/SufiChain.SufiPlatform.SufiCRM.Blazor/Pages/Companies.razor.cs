using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiCRM.Pages;

public partial class Companies : CrmDealComponentBase
{
    [Inject] protected ICompanyAppService CompanyAppService { get; set; } = default!;
    [Inject] protected IContactCompanyLinkAppService LinkAppService { get; set; } = default!;
    [Inject] protected IContactAppService ContactAppService { get; set; } = default!;

    private List<CompanyDto> _companies = new();
    private List<ContactDto> _contacts = new();
    private List<ContactCompanyLinkDto> _links = new();
    private CreateUpdateCompanyDto _model = new();
    private bool _editorOpen;
    private Guid? _editingId;
    private string _selectedContactId = string.Empty;
    private string? _jobTitle;
    private string? _keyword;
    private Dictionary<Guid, List<ContactCompanyLinkDto>> _companyLinks = new();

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
        var result = await CompanyAppService.GetListAsync(new GetCompaniesInput
        {
            MaxResultCount = 50,
            SkipCount = 0,
            Keyword = string.IsNullOrWhiteSpace(_keyword) ? null : _keyword.Trim()
        });
        _companies = result.Items.ToList();
        _companyLinks = new Dictionary<Guid, List<ContactCompanyLinkDto>>();
        foreach (var company in _companies)
        {
            var links = await LinkAppService.GetListByCompanyAsync(company.Id);
            _companyLinks[company.Id] = links.Items.ToList();
        }
        try
        {
            var contacts = await ContactAppService.GetListAsync(new GetContactsInput { MaxResultCount = 50, SkipCount = 0 });
            _contacts = contacts.Items.ToList();
        }
        catch (AbpAuthorizationException)
        {
            _contacts = new List<ContactDto>();
        }
    }

    protected virtual Task OpenCreateAsync()
    {
        _editingId = null;
        _model = new CreateUpdateCompanyDto();
        _links = new List<ContactCompanyLinkDto>();
        _editorOpen = true;
        return Task.CompletedTask;
    }

    protected virtual async Task OpenEditAsync(CompanyDto company)
    {
        _editingId = company.Id;
        _model = new CreateUpdateCompanyDto
        {
            Name = company.Name,
            Website = company.Website,
            Email = company.Email,
            PhoneNumber = company.PhoneNumber
        };
        var links = await LinkAppService.GetListByCompanyAsync(company.Id);
        _links = links.Items.ToList();
        _companyLinks[company.Id] = _links.ToList();
        _editorOpen = true;
    }

    protected virtual async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(_model.Name))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            if (_editingId.HasValue)
            {
                await CompanyAppService.UpdateAsync(_editingId.Value, _model);
            }
            else
            {
                await CompanyAppService.CreateAsync(_model);
            }

            await CloseEditorAsync();
            await LoadAsync();
        });
    }

    protected virtual async Task DeleteAsync(CompanyDto company)
    {
        if (!await Message.ConfirmAsync(L["ConfirmDeleteCompany"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await CompanyAppService.DeleteAsync(company.Id);
            await LoadAsync();
        });
    }

    protected virtual async Task LinkAsync()
    {
        if (_editingId is null || !Guid.TryParse(_selectedContactId, out var contactId))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await LinkAppService.LinkAsync(new LinkContactToCompanyInput
            {
                CompanyId = _editingId.Value,
                ContactId = contactId,
                JobTitle = _jobTitle
            });
            var links = await LinkAppService.GetListByCompanyAsync(_editingId.Value);
            _links = links.Items.ToList();
            _companyLinks[_editingId.Value] = _links.ToList();
            _jobTitle = null;
            _selectedContactId = string.Empty;
        });
    }

    protected virtual async Task UnlinkAsync(ContactCompanyLinkDto link)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await LinkAppService.UnlinkAsync(link.CompanyId, link.ContactId);
            _links = _links.Where(x => x.Id != link.Id).ToList();
            _companyLinks[link.CompanyId] = _links.ToList();
        });
    }

    protected virtual IReadOnlyList<ContactCompanyLinkDto> LinksFor(Guid companyId) =>
        _companyLinks.TryGetValue(companyId, out var links) ? links : [];

    protected virtual string ContactName(Guid contactId)
    {
        return _contacts.FirstOrDefault(x => x.Id == contactId)?.DisplayName ?? contactId.ToString();
    }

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
