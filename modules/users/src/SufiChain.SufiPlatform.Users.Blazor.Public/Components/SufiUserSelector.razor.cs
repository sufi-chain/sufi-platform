using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SufiChain.SufiPlatform.Users;

namespace SufiChain.SufiPlatform.Users.Blazor.Public.Components;

public partial class SufiUserSelector : UsersPublicComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadUsers = "load-users";
    }

    [Parameter]
    public Guid? UserId { get; set; }

    [Parameter]
    public EventCallback<Guid?> UserIdChanged { get; set; }

    [Parameter]
    public EventCallback<UserLookupDto?> SelectedUserChanged { get; set; }

    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool AllowClear { get; set; } = true;

    [Parameter]
    public bool SelectionOnButton { get; set; }

    private IUserLookupAppService UserLookupAppService => LazyGetRequiredService(ref _userLookupAppService);
    private IUserLookupAppService? _userLookupAppService;

    private bool _showDialog;
    private UserLookupDto? _selectedUser;
    private UserLookupDto? _dialogSelection;
    private IReadOnlyList<UserLookupDto> _dialogUsers = [];
    private string? _filter;
    private int _pageIndex;
    private int _pageSize = 10;
    private long _totalCount;
    private Guid? _loadedUserId;

    protected bool HasSelectedUser => _selectedUser is not null;

    protected bool HasDialogSelection => _dialogSelection is not null;

    protected string SelectedUserSummary => _selectedUser is null
        ? string.Empty
        : $"{_selectedUser.DisplayName} ({_selectedUser.UserName})";

    protected override async Task OnParametersSetAsync()
    {
        if (UserId.HasValue && UserId != _loadedUserId)
        {
            await LoadSelectedUserAsync(UserId.Value);
        }
        else if (!UserId.HasValue && _loadedUserId.HasValue)
        {
            _selectedUser = null;
            _loadedUserId = null;
        }
    }

    public virtual async Task OpenAsync()
    {
        _dialogSelection = _selectedUser;
        _filter = null;
        _pageIndex = 0;
        _showDialog = true;
        await LoadDialogUsersAsync();
    }

    public virtual Task CloseAsync()
    {
        _showDialog = false;
        return Task.CompletedTask;
    }

    private async Task LoadSelectedUserAsync(Guid userId)
    {
        try
        {
            _selectedUser = await UserLookupAppService.GetAsync(userId);
            _loadedUserId = userId;
        }
        catch
        {
            _selectedUser = null;
            _loadedUserId = userId;
        }
    }

    private Task LoadDialogUsersAsync()
    {
        return ExecuteWithLoadingAsync(async () =>
        {
            var result = await UserLookupAppService.SearchAsync(new UserLookupSearchInput
            {
                Filter = _filter,
                SkipCount = Math.Max(0, _pageIndex * _pageSize),
                MaxResultCount = _pageSize
            });
            _totalCount = result.TotalCount;
            _dialogUsers = result.Items;
        }, LoadingKeys.LoadUsers);
    }

    private async Task OnFilterChangedAsync()
    {
        _pageIndex = 0;
        await LoadDialogUsersAsync();
    }

    private async Task PreviousPageAsync()
    {
        if (_pageIndex == 0)
        {
            return;
        }

        _pageIndex--;
        await LoadDialogUsersAsync();
    }

    private async Task NextPageAsync()
    {
        if ((_pageIndex + 1) * _pageSize >= _totalCount)
        {
            return;
        }

        _pageIndex++;
        await LoadDialogUsersAsync();
    }

    private Task OnRowClickedAsync(UserLookupDto item)
    {
        _dialogSelection = item;
        return Task.CompletedTask;
    }

    private async Task OnClearKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.Key is "Enter" or " ")
        {
            await ClearAsync();
        }
    }

    private async Task ConfirmAsync()
    {
        if (_dialogSelection == null)
        {
            return;
        }

        _selectedUser = _dialogSelection;
        _loadedUserId = _selectedUser.Id;
        await UserIdChanged.InvokeAsync(_selectedUser.Id);
        await SelectedUserChanged.InvokeAsync(_selectedUser);
        await CloseAsync();
    }

    private async Task ClearAsync()
    {
        _selectedUser = null;
        _loadedUserId = null;
        await UserIdChanged.InvokeAsync(null);
        await SelectedUserChanged.InvokeAsync(null);
    }

    private async Task OnDialogOpenChangedAsync(bool isOpen)
    {
        if (!isOpen)
        {
            await CloseAsync();
        }
    }
}
