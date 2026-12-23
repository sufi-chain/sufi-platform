using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Identity;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.Identity.Blazor.Components;

public partial class UserEditor : IdentityComponentBase
{
    private const string UsersRoute = "/panel/admin/identity/users";

    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    private IIdentityUserAppService UserAppService => LazyGetRequiredService(ref _userAppService);
    private IIdentityUserAppService? _userAppService;

    private IIdentityRoleAppService RoleAppService => LazyGetRequiredService(ref _roleAppService);
    private IIdentityRoleAppService? _roleAppService;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    private IPageTrail PageTrail { get; set; } = default!;

    [Parameter]
    public Guid? UserId { get; set; }

    private readonly IdentityUserCreateDto _createModel = new()
    {
        IsActive = true,
        LockoutEnabled = true
    };

    private IdentityUserUpdateDto _updateModel = new();
    private List<IdentityRoleDto> _roles = new();
    private HashSet<string> _selectedRoles = new();
    private int _activeTab;
    private bool _ready;
    private bool _loadFailed;
    private string? _userNameError;
    private string? _emailError;
    private string? _passwordError;
    private Guid? _loadedUserId;
    private bool _emailConfirmed;

    private bool IsEdit => UserId.HasValue;

    private IdentityUserCreateOrUpdateDtoBase Editor => IsEdit ? _updateModel : _createModel;

    private object FormModel => IsEdit ? _updateModel : _createModel;

    private EditContext? EditContext { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender || _loadedUserId != UserId)
        {
            _loadedUserId = UserId;
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        _ready = false;
        _loadFailed = false;
        _activeTab = 0;
        await ExecuteWithLoadingAsync(async () =>
        {
            var roles = await RoleAppService.GetAllListAsync();
            _roles = roles.Items.ToList();

            if (UserId is Guid userId)
            {
                var user = await UserAppService.GetAsync(userId);
                _updateModel = new IdentityUserUpdateDto
                {
                    UserName = user.UserName,
                    Name = user.Name,
                    Surname = user.Surname,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber,
                    IsActive = user.IsActive,
                    LockoutEnabled = user.LockoutEnabled,
                    ConcurrencyStamp = user.ConcurrencyStamp
                };
                _emailConfirmed = user.EmailConfirmed;
                PageTrail.SetEntity(user.UserName);

                var userRoles = await UserAppService.GetRolesAsync(userId);
                _selectedRoles = userRoles.Items.Select(r => r.Name).ToHashSet();
            }
            else
            {
                _selectedRoles = new HashSet<string>();
            }

            EditContext = new EditContext(FormModel);
            _ready = true;
        }, LoadingKeys.Load);

        if (!_ready && !IsDisposed)
        {
            _loadFailed = true;
            await InvokeAsync(StateHasChanged);
        }
    }

    private void OnRoleToggled(string roleName, bool isSelected)
    {
        if (isSelected)
        {
            _selectedRoles.Add(roleName);
        }
        else
        {
            _selectedRoles.Remove(roleName);
        }
    }

    private async Task SaveFromToolbarAsync()
    {
        if (!_ready || IsOperationLoading(LoadingKeys.Save))
        {
            return;
        }

        if (EditContext is null || !EditContext.Validate())
        {
            return;
        }

        await SaveAsync();
    }

    private void Cancel()
    {
        NavigationManager.NavigateTo(UsersRoute);
    }

    private Task SaveAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (!_ready)
        {
            return;
        }

        _userNameError = null;
        _emailError = null;
        _passwordError = null;

        try
        {
            if (UserId is Guid userId)
            {
                _updateModel.RoleNames = _selectedRoles.ToArray();
                await UserAppService.UpdateAsync(userId, _updateModel);
                await Notify.SuccessAsync(L["UserUpdatedSuccessfully"]);
            }
            else
            {
                _createModel.RoleNames = _selectedRoles.ToArray();
                await UserAppService.CreateAsync(_createModel);
                await Notify.SuccessAsync(L["UserCreatedSuccessfully"]);
            }
        }
        catch (AbpIdentityResultException exception)
        {
            ApplyIdentityErrors(exception);
            return;
        }

        NavigationManager.NavigateTo(UsersRoute);
    }, LoadingKeys.Save);

    private void ApplyIdentityErrors(AbpIdentityResultException exception)
    {
        foreach (var error in exception.IdentityResult.Errors)
        {
            var message = LocalizeIdentityError(error);
            var code = error.Code ?? string.Empty;
            if (code.Contains("UserName", StringComparison.OrdinalIgnoreCase))
            {
                _userNameError = message;
            }
            else if (code.Contains("Email", StringComparison.OrdinalIgnoreCase))
            {
                _emailError = message;
            }
            else if (code.Contains("Password", StringComparison.OrdinalIgnoreCase))
            {
                _passwordError = message;
            }
            else
            {
                _userNameError ??= message;
            }
        }
    }

    private string LocalizeIdentityError(IdentityError error)
    {
        if (!string.IsNullOrWhiteSpace(error.Code))
        {
            var localized = L[$"IdentityError:{error.Code}"];
            if (!localized.ResourceNotFound)
            {
                return localized.Value;
            }
        }

        return error.Description;
    }
}
