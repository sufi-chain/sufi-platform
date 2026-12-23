using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiBlazor.Components.Actions;
using SufiChain.SufiBlazor.Components;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Components;

public partial class ContactInvitationDialog : ContactsComponentBase
{
    [Inject]
    protected IJSRuntime JsRuntime { get; set; } = default!;

    [Inject]
    protected IContactInvitationSettingsAppService InvitationSettings { get; set; } = default!;

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    private ContactDto? _contact;
    private string _channelLabel = string.Empty;

    protected static class LoadingKeys
    {
        public const string Invite = "invite";
    }

    /// <summary>
    /// End adornment rendering the copy-link button for the invitation link field.
    /// </summary>
    protected virtual RenderFragment CopyAdornment => builder =>
    {
        builder.OpenComponent<SbButton>(0);
        builder.AddAttribute(1, "Size", SbSize.Sm);
        builder.AddAttribute(2, "Variant", SbButtonVariant.Outline);
        builder.AddAttribute(3, "OnClick", EventCallback.Factory.Create<MouseEventArgs>(this, _ => CopyLinkAsync()));
        builder.AddAttribute(4, "ChildContent", (RenderFragment)(child =>
        {
            child.AddContent(0, L["CopyLink"]);
        }));
        builder.CloseComponent();
    };

    /// <summary>
    /// Displays the invitation details for the given contact.
    /// </summary>
    public virtual void Show(ContactDto contact)
    {
        _contact = contact;
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        _channelLabel = await InvitationChannelLabelAsync();
    }

    protected virtual async Task SendAsync()
    {
        if (_contact == null || !await ConfirmInvitationSendAsync(_contact))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await ContactAppService.SendInvitationAsync(_contact.Id);
            _contact = await ContactAppService.GetAsync(_contact.Id);
            await Message.SuccessAsync(L["InvitationSent"]);
        }, LoadingKeys.Invite);
    }

    protected virtual async Task ResendAsync()
    {
        if (_contact == null || !await ConfirmInvitationSendAsync(_contact))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await ContactAppService.ResendInvitationAsync(_contact.Id);
            _contact = await ContactAppService.GetAsync(_contact.Id);
            await Message.SuccessAsync(L["InvitationSent"]);
        }, LoadingKeys.Invite);
    }

    protected virtual async Task RevokeAsync()
    {
        if (_contact == null)
        {
            return;
        }

        if (!await Message.ConfirmAsync(L["ConfirmRevokeInvitation"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await ContactAppService.RevokeInvitationAsync(_contact.Id);
            _contact = await ContactAppService.GetAsync(_contact.Id);
            await Message.SuccessAsync(L["InvitationRevoked"]);
        }, LoadingKeys.Invite);
    }

    protected virtual async Task CopyLinkAsync()
    {
        if (_contact?.InvitationShortUrl == null)
        {
            return;
        }

        try
        {
            await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", _contact.InvitationShortUrl);
            await Message.SuccessAsync(L["CopiedToClipboard"]);
        }
        catch
        {
            await Message.ErrorAsync(_contact.InvitationShortUrl);
        }
    }

    protected virtual async Task OnOpenChangedAsync(bool value)
    {
        Open = value;
        if (!Open)
        {
            _contact = null;
        }
        await OpenChanged.InvokeAsync(Open);
    }

    protected virtual async Task CloseAsync()
    {
        Open = false;
        await OpenChanged.InvokeAsync(Open);
    }

    protected virtual async Task<bool> ConfirmInvitationSendAsync(ContactDto contact)
    {
        var channel = string.IsNullOrWhiteSpace(_channelLabel)
            ? await InvitationChannelLabelAsync()
            : _channelLabel;
        return await Message.ConfirmAsync(L["ConfirmSendInvitation", InvitationRecipient(contact), channel]);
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

    protected virtual string ResolveChannel(ContactDto contact)
    {
        if (!string.IsNullOrWhiteSpace(contact.Email) && !string.IsNullOrWhiteSpace(contact.PhoneNumber))
        {
            return $"{contact.Email} / {contact.PhoneNumber}";
        }

        return !string.IsNullOrWhiteSpace(contact.Email) ? contact.Email! : (contact.PhoneNumber ?? "-");
    }
}
