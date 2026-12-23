using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.SufiCom.Templates;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.Users;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

[Authorize(SufiComPermissions.Admin.Notifications.Send)]
public partial class NotificationComposer : SufiComComponentBase
{
    protected static class LoadingKeys
    {
        public const string Send = "send-notification";
        public const string Preview = "preview-notification";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected INotificationComposerAppService NotificationAppService { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private SendNotificationInput _input = new()
    {
        Source = "SufiCom.Admin",
        Channels = NotificationChannels.InApp,
        Severity = NotificationSeverity.Info,
        Recipients = new List<NotificationRecipientInput> { new() }
    };

    private bool _useTemplate = true;
    private bool _useInApp = true;
    private bool _useEmail;
    private bool _useSms;
    private bool _useVoice;
    private bool _useTelegram;
    private bool _showPreview;
    private int _step;
    private bool _showMessageDetails;
    private readonly Dictionary<NotificationChannels, string> _channelTemplates = new();
    private string? _crmSourceName;
    private bool _crmOpen;
    private string? _crmKeyword;
    private string _crmStatus = "all";
    private int _crmSkip;
    private long _crmTotal;
    private List<NotificationRecipientHit> _crmHits = new();
    private readonly HashSet<Guid> _crmSelected = new();
    private const int CrmPageSize = 20;

    private NotificationPreviewDto? _preview;
    private List<TemplateVariableValue> _templateVariables = new();

    private bool CanPreview => _useTemplate && !string.IsNullOrWhiteSpace(_input.TemplateName);

    private NotificationComposerState ComposerState => new(
        _useTemplate,
        HasRequiredTemplates(),
        !string.IsNullOrWhiteSpace(_input.Title),
        !string.IsNullOrWhiteSpace(_input.Body),
        _input.Channels != NotificationChannels.None,
        _input.ToAllUsers,
        _useInApp,
        _input.Recipients.Any(HasRecipientAddress),
        EmailChannelError() != null);

    private bool CanSend => NotificationComposerReadiness.CanSend(ComposerState);

    private bool CanContinue => _step switch
    {
        0 => ComposerState.HasChannel,
        1 => ComposerState.HasContent,
        2 => ComposerState.HasAudience && EmailChannelError() == null,
        _ => false
    };

    private bool ShowRecipientList => !_input.ToAllUsers || ContentChannels().Count > 0;

    private bool ShowUserField => _useInApp && !_input.ToAllUsers;

    protected override void OnInitialized()
    {
        PageLayout.Title = L["NotificationComposer"];
    }

    protected override async Task OnInitializedAsync()
    {
        var sources = await NotificationAppService.GetRecipientSourceNamesAsync();
        _crmSourceName = sources.FirstOrDefault(name =>
            string.Equals(name, "crm-contacts", StringComparison.OrdinalIgnoreCase));
    }

    private void ToggleChannel(NotificationChannels channel, bool enabled)
    {
        switch (channel)
        {
            case NotificationChannels.InApp:
                _useInApp = enabled;
                if (!enabled)
                {
                    _input.ToAllUsers = false;
                }
                break;
            case NotificationChannels.Email:
                _useEmail = enabled;
                break;
            case NotificationChannels.Sms:
                _useSms = enabled;
                break;
            case NotificationChannels.Voice:
                _useVoice = enabled;
                break;
            case NotificationChannels.Telegram:
                _useTelegram = enabled;
                break;
        }

        _input.Channels = BuildChannels();
    }

    private void OnUseTemplateChanged(bool useTemplate)
    {
        _useTemplate = useTemplate;
        if (!useTemplate)
        {
            _input.TemplateName = null;
            _templateVariables.Clear();
        }
    }

    private Task OnTemplateSelectedAsync(string templateKey)
    {
        _input.TemplateName = templateKey;
        var channel = ContentChannels().FirstOrDefault();
        if (channel != NotificationChannels.None)
        {
            _channelTemplates[channel] = templateKey;
        }

        if (_templateVariables.Count == 0)
        {
            AddTemplateVariable();
        }

        return Task.CompletedTask;
    }

    private Task OnChannelTemplateSelectedAsync(NotificationChannels channel, string templateKey)
    {
        _channelTemplates[channel] = templateKey;
        _input.TemplateName ??= templateKey;
        if (_templateVariables.Count == 0)
        {
            AddTemplateVariable();
        }

        return Task.CompletedTask;
    }

    private void AddTemplateVariable()
    {
        var index = _templateVariables.Count + 1;
        var key = $"variable{index}";
        while (_templateVariables.Any(x => x.Key == key))
        {
            index++;
            key = $"variable{index}";
        }

        _templateVariables.Add(new TemplateVariableValue { Key = key });
    }

    private void RemoveTemplateVariable(TemplateVariableValue variable)
    {
        _templateVariables.Remove(variable);
    }

    private void AddRecipient()
    {
        _input.Recipients.Add(new NotificationRecipientInput());
    }

    private void RemoveRecipient(int index)
    {
        if (index >= 0 && index < _input.Recipients.Count)
        {
            _input.Recipients.RemoveAt(index);
        }

        if (_input.Recipients.Count == 0)
        {
            AddRecipient();
        }
    }

    private void OnRecipientUserSelected(NotificationRecipientInput recipient, UserLookupDto? user)
    {
        if (user == null)
        {
            recipient.DisplayName = null;
            return;
        }

        recipient.Email = user.Email;
        recipient.PhoneNumber = user.PhoneNumber;
        recipient.DisplayName = user.DisplayName;
    }

    private Task PreviewAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (!CanPreview)
        {
            await Message.WarnAsync(L["Message:SelectTemplateBeforePreview"]);
            return;
        }

        _preview = await NotificationAppService.PreviewAsync(new NotificationPreviewInput
        {
            TemplateName = _input.TemplateName!,
            TemplateData = BuildTemplateData(),
            Culture = _input.Culture
        });
        _showPreview = true;
    }, LoadingKeys.Preview);

    private Task SendAsync() => ExecuteWithLoadingAsync(async () =>
    {
        _input.Channels = BuildChannels();
        _input.TemplateData = BuildTemplateData();

        var emailError = EmailChannelError();
        if (emailError != null)
        {
            await Message.WarnAsync(emailError);
            return;
        }

        if (!_useTemplate)
        {
            _input.TemplateName = null;
            _input.ChannelTemplates.Clear();
            _input.TemplateData.Clear();
        }
        else
        {
            _input.ChannelTemplates = _channelTemplates.ToDictionary(
                pair => pair.Key.ToString(),
                pair => pair.Value);
        }

        _input.Recipients = _input.Recipients.Where(HasRecipientAddress).ToList();

        if (!CanSend)
        {
            await Message.WarnAsync(L["Message:NotificationComposerInvalid"]);
            return;
        }

        if (!await Message.ConfirmAsync(L["ConfirmSendNotification"]))
        {
            return;
        }

        var result = await NotificationAppService.SendAsync(_input);
        await Notify.SuccessAsync(L["Message:NotificationSent", result.NotificationId]);
        ResetForm();
    }, LoadingKeys.Send);

    private void NavigateToDashboardAsync()
    {
        NavigationManager.NavigateTo("/panel/communications/providers/notifications/dashboard");
    }

    private NotificationChannels BuildChannels()
    {
        var channels = NotificationChannels.None;
        if (_useInApp)
        {
            channels |= NotificationChannels.InApp;
        }

        if (_useEmail)
        {
            channels |= NotificationChannels.Email;
        }

        if (_useSms)
        {
            channels |= NotificationChannels.Sms;
        }

        if (_useVoice)
        {
            channels |= NotificationChannels.Voice;
        }

        if (_useTelegram)
        {
            channels |= NotificationChannels.Telegram;
        }

        return channels;
    }

    private Dictionary<string, object> BuildTemplateData()
    {
        return _templateVariables
            .Where(x => !string.IsNullOrWhiteSpace(x.Key))
            .GroupBy(x => x.Key.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => (object)(x.Last().Value ?? string.Empty));
    }

    private string? EmailChannelError()
    {
        return NotificationEmailRules.Validate(_input, key => L[key].Value).FirstOrDefault()?.ErrorMessage;
    }

    private static bool HasRecipientAddress(NotificationRecipientInput recipient)
    {
        return recipient.UserId.HasValue
            || !string.IsNullOrWhiteSpace(recipient.Email)
            || !string.IsNullOrWhiteSpace(recipient.PhoneNumber)
            || !string.IsNullOrWhiteSpace(recipient.TelegramUserId);
    }

    private void ResetForm()
    {
        _input = new SendNotificationInput
        {
            Source = "SufiCom.Admin",
            Channels = NotificationChannels.InApp,
            Severity = NotificationSeverity.Info,
            Recipients = new List<NotificationRecipientInput> { new() }
        };
        _useTemplate = true;
        _useInApp = true;
        _useEmail = false;
        _useSms = false;
        _useVoice = false;
        _useTelegram = false;
        _channelTemplates.Clear();
        _showPreview = false;
        _preview = null;
        _templateVariables = new List<TemplateVariableValue>();
        _step = 0;
        _showMessageDetails = false;
    }

    private void Continue()
    {
        if (!CanContinue || _step >= 3)
        {
            return;
        }

        _step++;
    }

    private void Back()
    {
        if (_step > 0)
        {
            _step--;
        }
    }

    private Task OnStepChangedAsync(int step)
    {
        if (step <= _step)
        {
            _step = step;
        }

        return Task.CompletedTask;
    }

    private string SelectedChannelSummary()
    {
        var labels = new List<string>();
        if (_useInApp)
        {
            labels.Add(L["Channel.InApp"].Value);
        }

        if (_useEmail)
        {
            labels.Add(L["Channel.Email"].Value);
        }

        if (_useSms)
        {
            labels.Add(L["Channel.Sms"].Value);
        }

        if (_useVoice)
        {
            labels.Add(L["Channel.Voice"].Value);
        }

        if (_useTelegram)
        {
            labels.Add(L["Channel.Telegram"].Value);
        }

        return string.Join(" · ", labels);
    }

    private string MessageSummary()
    {
        if (!_useTemplate)
        {
            return string.IsNullOrWhiteSpace(_input.Title)
                ? L["Composer.LiteralMessage"].Value
                : _input.Title!;
        }

        IEnumerable<string> keys = ContentChannels().Count > 1
            ? ContentChannels().Select(TemplateKeyFor).OfType<string>()
            : new[] { _input.TemplateName }.OfType<string>();
        var text = string.Join(" · ", keys.Where(key => !string.IsNullOrWhiteSpace(key)));
        return string.IsNullOrWhiteSpace(text) ? L["Composer.NoTemplate"].Value : text;
    }

    private string AudienceSummary()
    {
        var count = _input.Recipients.Count(HasRecipientAddress);
        if (_input.ToAllUsers && _useInApp && count == 0)
        {
            return L["Composer.AllUsers"].Value;
        }

        if (_input.ToAllUsers && _useInApp)
        {
            return $"{L["Composer.AllUsers"].Value} · {L["Composer.RecipientCount", count].Value}";
        }

        return L["Composer.RecipientCount", count].Value;
    }

    private bool HasRequiredTemplates()
    {
        if (!_useTemplate)
        {
            return false;
        }

        var channels = ContentChannels();
        if (channels.Count <= 1)
        {
            return !string.IsNullOrWhiteSpace(_input.TemplateName);
        }

        return channels.All(channel =>
            _channelTemplates.TryGetValue(channel, out var key) && !string.IsNullOrWhiteSpace(key));
    }

    private List<NotificationChannels> ContentChannels()
    {
        var channels = new List<NotificationChannels>();
        if (_useEmail)
        {
            channels.Add(NotificationChannels.Email);
        }

        if (_useSms)
        {
            channels.Add(NotificationChannels.Sms);
        }

        if (_useVoice)
        {
            channels.Add(NotificationChannels.Voice);
        }

        if (_useTelegram)
        {
            channels.Add(NotificationChannels.Telegram);
        }

        return channels;
    }

    private MessageChannel? SingleContentChannel()
    {
        var channels = ContentChannels();
        return channels.Count == 1 ? MessageChannelFor(channels[0]) : null;
    }

    private string? TemplateKeyFor(NotificationChannels channel)
    {
        return _channelTemplates.TryGetValue(channel, out var key) ? key : null;
    }

    private static MessageChannel MessageChannelFor(NotificationChannels channel)
    {
        return channel switch
        {
            NotificationChannels.Sms => MessageChannel.SMS,
            NotificationChannels.Voice => MessageChannel.Voice,
            NotificationChannels.Telegram => MessageChannel.Telegram,
            _ => MessageChannel.Email
        };
    }

    private string ChannelLabel(NotificationChannels channel)
    {
        return channel == NotificationChannels.Sms ? L["Channel.Sms"].Value : L[$"Channel.{channel}"].Value;
    }

    private NotificationAudienceGapCount AudienceGaps()
    {
        return NotificationAudienceGaps.Count(
            _input.Recipients,
            _useEmail,
            _useSms || _useVoice,
            _useInApp && !_input.ToAllUsers,
            _useTelegram);
    }

    private async Task OpenCrmContactsAsync()
    {
        _crmOpen = true;
        _crmSkip = 0;
        await SearchCrmContactsAsync();
    }

    private async Task SearchCrmContactsFromStartAsync()
    {
        _crmSkip = 0;
        await SearchCrmContactsAsync();
    }

    private async Task SearchCrmContactsAsync()
    {
        if (_crmSourceName == null)
        {
            return;
        }

        var (hasInvitation, isOnboarded) = ResolveCrmStatus(_crmStatus);
        var result = await NotificationAppService.SearchRecipientsAsync(new SearchNotificationRecipientsInput
        {
            SourceName = _crmSourceName,
            Keyword = string.IsNullOrWhiteSpace(_crmKeyword) ? null : _crmKeyword.Trim(),
            HasInvitation = hasInvitation,
            IsOnboarded = isOnboarded,
            SkipCount = _crmSkip,
            MaxResultCount = CrmPageSize
        });
        _crmHits = result.Items;
        _crmTotal = result.TotalCount;
    }

    private async Task CrmPreviousAsync()
    {
        _crmSkip = Math.Max(0, _crmSkip - CrmPageSize);
        await SearchCrmContactsAsync();
    }

    private async Task CrmNextAsync()
    {
        if (_crmSkip + _crmHits.Count >= _crmTotal)
        {
            return;
        }

        _crmSkip += CrmPageSize;
        await SearchCrmContactsAsync();
    }

    private void ToggleCrmSelection(Guid contactId, bool selected)
    {
        if (contactId == Guid.Empty)
        {
            return;
        }

        if (selected)
        {
            _crmSelected.Add(contactId);
        }
        else
        {
            _crmSelected.Remove(contactId);
        }
    }

    private void AddSelectedCrmContacts()
    {
        foreach (var hit in _crmHits.Where(hit => hit.ContactId.HasValue && _crmSelected.Contains(hit.ContactId.Value)))
        {
            if (_input.Recipients.Any(existing => IsSameRecipient(existing, hit)))
            {
                continue;
            }

            var blank = _input.Recipients.FirstOrDefault(recipient => !HasRecipientAddress(recipient) && !recipient.ContactId.HasValue);
            var row = blank ?? new NotificationRecipientInput();
            row.ContactId = hit.ContactId;
            row.UserId = hit.UserId;
            row.Email = hit.Email;
            row.PhoneNumber = hit.PhoneNumber;
            row.DisplayName = hit.DisplayName;
            row.FirstName = hit.FirstName;
            row.Surname = hit.Surname;
            row.TelegramUserId = hit.TelegramUserId;
            if (blank == null)
            {
                _input.Recipients.Add(row);
            }
        }

        _crmSelected.Clear();
        _crmOpen = false;
    }

    private static bool IsSameRecipient(NotificationRecipientInput existing, NotificationRecipientHit hit)
    {
        if (existing.ContactId.HasValue && existing.ContactId == hit.ContactId)
        {
            return true;
        }

        if (existing.UserId.HasValue && existing.UserId == hit.UserId)
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(existing.Email) &&
            string.Equals(existing.Email, hit.Email, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(existing.PhoneNumber) &&
            string.Equals(existing.PhoneNumber, hit.PhoneNumber, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(existing.TelegramUserId) &&
               string.Equals(existing.TelegramUserId, hit.TelegramUserId, StringComparison.Ordinal);
    }

    private static string CrmHitLabel(NotificationRecipientHit hit)
    {
        var name = string.IsNullOrWhiteSpace(hit.DisplayName) ? hit.Email ?? hit.PhoneNumber : hit.DisplayName;
        var address = hit.Email ?? hit.PhoneNumber;
        return string.IsNullOrWhiteSpace(address) || string.Equals(name, address, StringComparison.OrdinalIgnoreCase)
            ? name ?? string.Empty
            : $"{name} · {address}";
    }

    private static (bool? HasInvitation, bool? IsOnboarded) ResolveCrmStatus(string status)
    {
        return status switch
        {
            "invited" => (true, null),
            "notinvited" => (false, null),
            "onboarded" => (null, true),
            _ => (null, null)
        };
    }

    private sealed class TemplateVariableValue
    {
        public string Key { get; set; } = string.Empty;

        public string? Value { get; set; }
    }
}
