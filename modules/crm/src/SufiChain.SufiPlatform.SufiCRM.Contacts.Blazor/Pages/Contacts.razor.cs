using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using CrmContacts = SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Pages;

public partial class Contacts : ContactsComponentBase
{
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected IContactInvitationSettingsAppService InvitationSettings { get; set; } = default!;
    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;

    protected static class LoadingKeys
    {
        public const string Load = "load";
        public const string Delete = "delete";
        public const string Invite = "invite";
    }

    private SbDataGrid<ContactDto>? _gridRef;
    private long _totalCount;
    private int _pageIndex;
    private int _pageSize = 20;
    private string? _keyword;
    private string _statusFilter = string.Empty;

    private bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(_keyword) ||
        !string.IsNullOrWhiteSpace(_statusFilter);

    private bool _createEditOpen;
    private bool _importOpen;
    private bool _invitationOpen;

    private ContactCreateEditModal? _createEditModal;
    private ContactImportDialog? _importDialog;
    private ContactInvitationDialog? _invitationDialog;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await ExecuteWithLoadingAsync(
                () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
                LoadingKeys.Load);
        }
    }

    protected virtual async Task<SbDataResponse<ContactDto>> LoadContactsDataAsync(SbDataRequest request)
    {
        var (hasInvitation, isOnboarded) = ResolveStatusFilter(_statusFilter);

        var result = await ContactAppService.GetListAsync(new GetContactsInput
        {
            Sorting = request.Sorts.Count > 0
                ? string.Join(", ", request.Sorts.Select(s => s.Direction == SbSortDirection.Descending ? $"{s.Field} DESC" : s.Field))
                : "CreationTime DESC",
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            MaxResultCount = request.PageSize,
            Keyword = request.GetFilterValue("DisplayName", "Email", "UserName") ?? (string.IsNullOrWhiteSpace(_keyword) ? null : _keyword.Trim()),
            HasInvitation = hasInvitation,
            IsOnboarded = isOnboarded
        });

        _totalCount = result.TotalCount;
        return new SbDataResponse<ContactDto>(result.Items, result.TotalCount);
    }

    protected virtual Task OpenCreateAsync()
    {
        _createEditModal?.ShowForCreate();
        _createEditOpen = true;
        return Task.CompletedTask;
    }

    protected virtual async Task OpenEditAsync(ContactDto contact)
    {
        var detail = await ContactAppService.GetAsync(contact.Id);
        _createEditModal?.ShowForEdit(detail);
        _createEditOpen = true;
    }

    protected virtual Task OpenImportAsync()
    {
        _importOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task OpenInvitationAsync(ContactDto contact)
    {
        _invitationDialog?.Show(contact);
        _invitationOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task OpenInvitationSettingsAsync()
    {
        NavigationManager.NavigateTo(SettingsSectionLink.For(ContactInvitationSettingsSection.Id));
        return Task.CompletedTask;
    }

    protected virtual async Task SendInvitationAsync(ContactDto contact)
    {
        if (!await EnsureInvitationDestinationAsync())
        {
            return;
        }

        if (!await ConfirmInvitationSendAsync(contact))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                await ContactAppService.SendInvitationAsync(contact.Id);
                await Message.SuccessAsync(L["InvitationSent"]);
                await RefreshGridAsync();
            }
            catch (BusinessException exception) when (exception.Code == CrmContacts.ContactsErrorCodes.InvitationPublicOriginMissing)
            {
                await ShowInvitationDestinationMissingAsync();
            }
            catch (BusinessException exception) when (exception.Code == CrmContacts.ContactsErrorCodes.InvitationNotSent)
            {
                await Message.ErrorAsync(L[CrmContacts.ContactsErrorCodes.InvitationNotSent]);
            }
        }, LoadingKeys.Invite);
    }

    protected virtual async Task ResendInvitationAsync(ContactDto contact)
    {
        if (!await EnsureInvitationDestinationAsync())
        {
            return;
        }

        if (!await ConfirmInvitationSendAsync(contact))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                await ContactAppService.ResendInvitationAsync(contact.Id);
                await Message.SuccessAsync(L["InvitationSent"]);
                await RefreshGridAsync();
            }
            catch (BusinessException exception) when (exception.Code == CrmContacts.ContactsErrorCodes.InvitationPublicOriginMissing)
            {
                await ShowInvitationDestinationMissingAsync();
            }
            catch (BusinessException exception) when (exception.Code == CrmContacts.ContactsErrorCodes.InvitationNotSent)
            {
                await Message.ErrorAsync(L[CrmContacts.ContactsErrorCodes.InvitationNotSent]);
            }
        }, LoadingKeys.Invite);
    }

    protected virtual async Task CopyInvitationLinkAsync(ContactDto contact)
    {
        if (string.IsNullOrWhiteSpace(contact.InvitationShortUrl))
        {
            return;
        }

        try
        {
            await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", contact.InvitationShortUrl);
            await Message.SuccessAsync(L["CopiedToClipboard"]);
        }
        catch
        {
            await Message.ErrorAsync(contact.InvitationShortUrl);
        }
    }

    protected virtual async Task<bool> EnsureInvitationDestinationAsync()
    {
        try
        {
            var settings = await InvitationSettings.GetAsync();
            if (InvitationDestinationReady(settings))
            {
                return true;
            }
        }
        catch (Exception exception)
        {
            Logger.LogDebug(exception, "Invitation settings could not be read before send.");
            return true;
        }

        await ShowInvitationDestinationMissingAsync();
        return false;
    }

    protected static bool InvitationDestinationReady(ContactInvitationSettingsDto settings)
    {
        if (IsAbsoluteHttp(settings.AcceptUrlTemplate))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(settings.PublicChatUrlTemplate);
    }

    protected static bool IsAbsoluteHttp(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    protected virtual async Task ShowInvitationDestinationMissingAsync()
    {
        await Message.ErrorAsync(L[CrmContacts.ContactsErrorCodes.InvitationPublicOriginMissing]);
        await OpenInvitationSettingsAsync();
    }

    protected virtual async Task<bool> ConfirmInvitationSendAsync(ContactDto contact)
    {
        var recipient = InvitationRecipient(contact);
        var channel = await InvitationChannelLabelAsync();
        return await Message.ConfirmAsync(L["ConfirmSendInvitation", recipient, channel]);
    }

    protected virtual async Task<string> InvitationChannelLabelAsync()
    {
        try
        {
            var settings = await InvitationSettings.GetAsync();
            var names = (settings.Channels ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(name => L[$"Channel.{name}"].Value)
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .ToList();
            if (names.Count > 0)
            {
                return string.Join(", ", names);
            }
        }
        catch (Exception exception)
        {
            Logger.LogDebug(exception, "Invitation settings could not be read for the send confirmation.");
        }

        return L["Channel.Email"];
    }

    protected static string InvitationRecipient(ContactDto contact)
    {
        if (!string.IsNullOrWhiteSpace(contact.Email))
        {
            return contact.Email!;
        }

        if (!string.IsNullOrWhiteSpace(contact.PhoneNumber))
        {
            return contact.PhoneNumber!;
        }

        return contact.DisplayName ?? string.Empty;
    }

    protected virtual async Task RevokeInvitationAsync(ContactDto contact)
    {
        var confirmed = await Message.ConfirmAsync(L["ConfirmRevokeInvitation"]);
        if (!confirmed)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await ContactAppService.RevokeInvitationAsync(contact.Id);
            await Message.SuccessAsync(L["InvitationRevoked"]);
            await RefreshGridAsync();
        }, LoadingKeys.Invite);
    }

    protected virtual async Task DeleteAsync(ContactDto contact)
    {
        var confirmed = await Message.ConfirmAsync(L["ConfirmDeleteContact"]);
        if (!confirmed)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await ContactAppService.DeleteAsync(contact.Id);
            await Message.SuccessAsync(L["ContactDeleted"]);
            await RefreshGridAsync();
        }, LoadingKeys.Delete);
    }

    protected virtual Task OnCreateEditOpenChangedAsync(bool value)
    {
        _createEditOpen = value;
        return Task.CompletedTask;
    }

    protected virtual Task OnImportOpenChangedAsync(bool value)
    {
        _importOpen = value;
        return Task.CompletedTask;
    }

    protected virtual Task OnInvitationOpenChangedAsync(bool value)
    {
        _invitationOpen = value;
        return Task.CompletedTask;
    }

    protected virtual async Task OnImportedAsync()
    {
        await RefreshGridAsync();
    }

    protected virtual Task RefreshAsync() => RefreshGridAsync();

    protected virtual async Task ApplyFiltersAsync()
    {
        _pageIndex = 0;
        await RefreshGridAsync();
    }

    protected virtual async Task ClearFiltersAsync()
    {
        _keyword = null;
        _statusFilter = string.Empty;
        _pageIndex = 0;
        await RefreshGridAsync();
    }

    protected virtual async Task HandleFilterKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter")
        {
            await ApplyFiltersAsync();
        }
    }

    protected virtual async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await RefreshGridAsync();
    }

    protected virtual async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
        await RefreshGridAsync();
    }

    protected virtual Task RefreshGridAsync()
    {
        return ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.Load);
    }

    private static (bool? HasInvitation, bool? IsOnboarded) ResolveStatusFilter(string status)
    {
        return status switch
        {
            "invited" => (true, null),
            "notinvited" => (false, null),
            "onboarded" => (null, true),
            _ => (null, null)
        };
    }
}
