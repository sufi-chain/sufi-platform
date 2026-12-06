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
    public bool Multiple { get; set; }

    [Parameter]
    public IReadOnlyList<Guid> UserIds { get; set; } = [];

    [Parameter]
    public EventCallback<IReadOnlyList<Guid>> UserIdsChanged { get; set; }

    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool AllowClear { get; set; } = true;

    /// <summary>
    /// The chosen username is the button label. This is the default so every caller gets the same control.
    /// </summary>
    [Parameter]
    public bool SelectionOnButton { get; set; } = true;

    private IUserLookupAppService UserLookupAppService => LazyGetRequiredService(ref _userLookupAppService);
    private IUserLookupAppService? _userLookupAppService;

    private bool _showDialog;
    private UserLookupDto? _selectedUser;
    private List<UserLookupDto> _selectedUsers = [];
    private UserLookupDto? _dialogSelection;
    private List<UserLookupDto> _dialogSelectedUsers = [];
    private IReadOnlyList<UserLookupDto> _dialogUsers = [];
    private string? _filter;
    private int _pageIndex;
    private int _pageSize = 10;
    private long _totalCount;
    private Guid? _loadedUserId;
    private List<Guid> _loadedIds = [];

    protected bool UseButton => SelectionOnButton || Multiple;

    protected bool HasSelectedUser => Multiple ? _selectedUsers.Count > 0 : _selectedUser is not null;

    protected bool CanConfirm => Multiple || _dialogSelection is not null;

    protected string SelectedUserSummary => _selectedUser?.UserName ?? string.Empty;

    protected string TriggerText
    {
        get
        {
            if (Multiple)
            {
                return _selectedUsers.Count == 0 ? L["SelectUser"].Value : L["ChangeUser"].Value;
            }

            return HasSelectedUser ? SelectedUserSummary : L["SelectUser"].Value;
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        if (Multiple)
        {
            var ids = UserIds.Where(id => id != Guid.Empty).Distinct().ToList();
            if (!SameIds(ids, _loadedIds))
            {
                await LoadSelectedUsersAsync(ids);
            }

            return;
        }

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
        if (Disabled)
        {
            return;
        }

        _dialogSelection = _selectedUser;
        _dialogSelectedUsers = _selectedUsers.ToList();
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

    private async Task LoadSelectedUsersAsync(IReadOnlyList<Guid> userIds)
    {
        var loaded = new List<UserLookupDto>(userIds.Count);
        foreach (var userId in userIds)
        {
            try
            {
                loaded.Add(await UserLookupAppService.GetAsync(userId));
            }
            catch
            {
                loaded.Add(new UserLookupDto
                {
                    Id = userId,
                    UserName = userId.ToString("N")[..8]
                });
            }
        }

        _selectedUsers = loaded;
        _loadedIds = userIds.ToList();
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

    private bool IsDialogSelected(UserLookupDto user) =>
        Multiple
            ? _dialogSelectedUsers.Any(selected => selected.Id == user.Id)
            : _dialogSelection?.Id == user.Id;

    private Task OnRowClickedAsync(UserLookupDto item)
    {
        if (Multiple)
        {
            var index = _dialogSelectedUsers.FindIndex(user => user.Id == item.Id);
            if (index >= 0)
            {
                _dialogSelectedUsers.RemoveAt(index);
            }
            else
            {
                _dialogSelectedUsers.Add(item);
            }

            return Task.CompletedTask;
        }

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
        if (Multiple)
        {
            _selectedUsers = _dialogSelectedUsers
                .GroupBy(user => user.Id)
                .Select(group => group.First())
                .ToList();
            _loadedIds = _selectedUsers.Select(user => user.Id).ToList();
            await UserIdsChanged.InvokeAsync(_loadedIds);
            await CloseAsync();
            return;
        }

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

    private async Task RemoveSelectedAsync(Guid userId)
    {
        if (Disabled)
        {
            return;
        }

        _selectedUsers = _selectedUsers.Where(user => user.Id != userId).ToList();
        _loadedIds = _selectedUsers.Select(user => user.Id).ToList();
        await UserIdsChanged.InvokeAsync(_loadedIds);
    }

    private async Task ClearAsync()
    {
        if (Multiple)
        {
            _selectedUsers = [];
            _loadedIds = [];
            await UserIdsChanged.InvokeAsync(_loadedIds);
            return;
        }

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

    private static bool SameIds(IReadOnlyList<Guid> left, IReadOnlyList<Guid> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        var rightIds = right.ToHashSet();
        return left.All(rightIds.Contains);
    }
}
