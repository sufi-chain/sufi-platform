using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Contacts;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Components;

public partial class ChatContactPicker : ChatComponentBase, IDisposable
{
    private const int SearchDebounceMilliseconds = 300;
    private const int SearchPageSize = 40;

    private readonly Dictionary<Guid, ChatContactDto> _selectedContacts = new();
    private CancellationTokenSource? _searchDebounceCts;
    private bool _wasActive;

    [Parameter]
    public bool Active { get; set; }

    [Parameter]
    public bool AllowMultiple { get; set; }

    [Parameter]
    public IReadOnlyCollection<Guid> ExcludeUserIds { get; set; } = Array.Empty<Guid>();

    [Parameter]
    public IReadOnlyList<ChatContactDto> SelectedContacts { get; set; } = Array.Empty<ChatContactDto>();

    [Parameter]
    public EventCallback<IReadOnlyList<ChatContactDto>> SelectedContactsChanged { get; set; }

    [Parameter]
    public EventCallback<ChatContactDto> OnContactActivated { get; set; }

    [Inject]
    protected IChatContactAppService ContactAppService { get; set; } = default!;

    protected string FilterText { get; set; } = string.Empty;

    protected IReadOnlyList<ChatContactDto> Contacts { get; set; } = Array.Empty<ChatContactDto>();

    protected bool CanSearch =>
        !string.IsNullOrWhiteSpace(FilterText) &&
        FilterText.Trim().Length >= ChatContactSearchConsts.MinFilterLength;

    protected IReadOnlyList<ChatContactDto> SelectedContactList =>
        _selectedContacts.Values.ToList();

    protected IReadOnlyList<ChatContactDto> VisibleContacts =>
        Contacts.Where(contact => !ExcludeUserIds.Contains(contact.Id)).ToList();

    protected override void OnParametersSet()
    {
        if (Active && !_wasActive)
        {
            ResetSearchState();
            ReplaceSelectedContacts(SelectedContacts);
        }
        else if (!Active && _wasActive)
        {
            CancelPendingSearch();
        }

        _wasActive = Active;
    }

    protected virtual async Task OnFilterTextChangedAsync()
    {
        CancelPendingSearch();

        if (!CanSearch)
        {
            Contacts = Array.Empty<ChatContactDto>();
            IsLoading = false;
            return;
        }

        _searchDebounceCts = new CancellationTokenSource();
        var cancellationToken = _searchDebounceCts.Token;

        try
        {
            await Task.Delay(SearchDebounceMilliseconds, cancellationToken);
            await SearchAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }

    protected virtual async Task SearchAsync()
    {
        if (!CanSearch)
        {
            Contacts = Array.Empty<ChatContactDto>();
            return;
        }

        IsLoading = true;
        try
        {
            var result = await ContactAppService.SearchAsync(new SearchChatContactsInput
            {
                Filter = FilterText.Trim(),
                MaxResultCount = SearchPageSize,
                SkipCount = 0
            });

            Contacts = result.Items;
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected virtual async Task ActivateAsync(ChatContactDto contact)
    {
        if (AllowMultiple)
        {
            if (!_selectedContacts.Remove(contact.Id))
            {
                _selectedContacts[contact.Id] = contact;
            }

            await NotifySelectedContactsChangedAsync();
            return;
        }

        await OnContactActivated.InvokeAsync(contact);
    }

    protected virtual async Task RemoveSelectedAsync(ChatContactDto contact)
    {
        if (_selectedContacts.Remove(contact.Id))
        {
            await NotifySelectedContactsChangedAsync();
        }
    }

    protected virtual bool IsSelected(ChatContactDto contact) =>
        _selectedContacts.ContainsKey(contact.Id);

    protected virtual string GetDisplayName(ChatContactDto contact)
    {
        if (!string.IsNullOrWhiteSpace(contact.DisplayName))
        {
            return contact.DisplayName;
        }

        if (!string.IsNullOrWhiteSpace(contact.UserName))
        {
            return contact.UserName;
        }

        return contact.Email ?? string.Empty;
    }

    protected virtual string GetSecondaryText(ChatContactDto contact)
    {
        if (!string.IsNullOrWhiteSpace(contact.UserName) &&
            !string.Equals(contact.UserName, GetDisplayName(contact), StringComparison.Ordinal))
        {
            return contact.UserName;
        }

        return contact.Email ?? string.Empty;
    }

    protected virtual string GetInitials(ChatContactDto contact) =>
        ChatSessionUiAvatar.GetInitials(GetDisplayName(contact));

    public void Dispose()
    {
        CancelPendingSearch();
    }

    private void ResetSearchState()
    {
        CancelPendingSearch();
        FilterText = string.Empty;
        Contacts = Array.Empty<ChatContactDto>();
        IsLoading = false;
    }

    private void ReplaceSelectedContacts(IReadOnlyList<ChatContactDto> contacts)
    {
        _selectedContacts.Clear();
        foreach (var contact in contacts)
        {
            _selectedContacts[contact.Id] = contact;
        }
    }

    private Task NotifySelectedContactsChangedAsync()
    {
        return SelectedContactsChanged.InvokeAsync(SelectedContactList);
    }

    private void CancelPendingSearch()
    {
        var searchDebounceCts = Interlocked.Exchange(ref _searchDebounceCts, null);
        DisposeCancellationSource(searchDebounceCts);
    }
}
