using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.Pages.Projects;

public partial class ProjectAccessSection
{
    private const string UserKind = nameof(HelpDeskProjectAccessPrincipalKind.User);
    private const string RoleKind = nameof(HelpDeskProjectAccessPrincipalKind.Role);
    private const string OrganizationUnitKind = nameof(HelpDeskProjectAccessPrincipalKind.OrganizationUnit);

    protected static class LoadingKeys
    {
        public const string Load = "access-load";
        public const string Save = "access-save";
    }

    [Parameter] public Guid ProjectId { get; set; }

    [Parameter] public bool CanEdit { get; set; }

    private IHelpDeskProjectAccessAppService AccessAppService => LazyGetRequiredService(ref _accessAppService);
    private IHelpDeskProjectAccessAppService? _accessAppService;

    private List<HelpDeskProjectAccessGrantDto> _grants = [];
    private string _principalKind = UserKind;
    private Guid? _userId;
    private Guid? _roleId;
    private Guid? _organizationUnitId;
    private Guid _loadedProjectId;

    private Guid? SelectedPrincipalId => _principalKind switch
    {
        RoleKind => _roleId,
        OrganizationUnitKind => _organizationUnitId,
        _ => _userId
    };

    protected override async Task OnParametersSetAsync()
    {
        if (ProjectId == Guid.Empty || ProjectId == _loadedProjectId)
        {
            return;
        }

        _loadedProjectId = ProjectId;
        await LoadAsync();
    }

    protected virtual async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _grants = await AccessAppService.GetListAsync(ProjectId);
        }, LoadingKeys.Load);
    }

    protected virtual Task OnKindChanged(string kind)
    {
        _principalKind = string.IsNullOrWhiteSpace(kind) ? UserKind : kind;
        _userId = null;
        _roleId = null;
        _organizationUnitId = null;
        return Task.CompletedTask;
    }

    protected virtual async Task GrantAsync()
    {
        if (!CanEdit || SelectedPrincipalId is not { } principalId || principalId == Guid.Empty)
        {
            return;
        }

        if (!Enum.TryParse<HelpDeskProjectAccessPrincipalKind>(_principalKind, out var kind))
        {
            kind = HelpDeskProjectAccessPrincipalKind.User;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await AccessAppService.GrantAsync(ProjectId, new GrantHelpDeskProjectAccessInput
            {
                PrincipalKind = kind,
                PrincipalId = principalId
            });
            _userId = null;
            _roleId = null;
            _organizationUnitId = null;
            await Message.SuccessAsync(L["HelpDesk:AccessGrantAdded"]);
            _grants = await AccessAppService.GetListAsync(ProjectId);
        }, LoadingKeys.Save);
    }

    protected virtual async Task RevokeAsync(Guid grantId)
    {
        if (!CanEdit)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await AccessAppService.RevokeAsync(ProjectId, grantId);
            await Message.SuccessAsync(L["HelpDesk:AccessGrantRemoved"]);
            _grants = await AccessAppService.GetListAsync(ProjectId);
        }, LoadingKeys.Save);
    }

    protected virtual string PrincipalKindLabel(HelpDeskProjectAccessPrincipalKind kind) => kind switch
    {
        HelpDeskProjectAccessPrincipalKind.Role => L["HelpDesk:AccessPrincipalKind.Role"],
        HelpDeskProjectAccessPrincipalKind.OrganizationUnit => L["HelpDesk:AccessPrincipalKind.OrganizationUnit"],
        _ => L["HelpDesk:AccessPrincipalKind.User"]
    };

    protected virtual string MissingPrincipalLabel(HelpDeskProjectAccessPrincipalKind kind) => kind switch
    {
        HelpDeskProjectAccessPrincipalKind.Role => L["HelpDesk:AccessPrincipalMissing.Role"],
        HelpDeskProjectAccessPrincipalKind.OrganizationUnit => L["HelpDesk:AccessPrincipalMissing.OrganizationUnit"],
        _ => L["HelpDesk:AccessPrincipalMissing.User"]
    };

    protected static string ShortPrincipalId(Guid principalId) => principalId.ToString("N")[..8];
}
