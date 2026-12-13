using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Templates;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Components;

[Authorize(ContactsPermissions.Contacts.SendInvitation)]
public partial class ContactInvitationSettingsDialog : ContactsComponentBase, IEditableSettingGroup
{
    private readonly SettingGroupEditor<InvitationEditorState> _edits;
    private bool _loaded;

    public ContactInvitationSettingsDialog()
    {
        _edits = new SettingGroupEditor<InvitationEditorState>(ReadEditorState, WriteEditorState);
    }

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject] protected IMessageTemplateAppService TemplateAppService { get; set; } = default!;

    [Inject] protected IHelpDeskProjectAppService ProjectAppService { get; set; } = default!;

    [Inject] protected ILiveChatInboxAppService InboxAppService { get; set; } = default!;

    [Inject] protected IStringLocalizer<SufiComResource> SufiComLocalizer { get; set; } = default!;

    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;

    private IContactInvitationSettingsAppService InvitationSettings =>
        LazyGetRequiredService(ref _invitationSettings);

    private IContactInvitationSettingsAppService? _invitationSettings;

    private ContactInvitationSettingsDto? _settings;
    private int _expirationDays = ContactsConsts.DefaultInvitationExpirationDays;
    private string _publicPageUrl = string.Empty;
    private List<InvitationChannelOptionDto> _channelOptions = new();
    private IReadOnlyList<string> _selectedChannels = Array.Empty<string>();
    private Dictionary<string, string> _channelTemplates = new(StringComparer.OrdinalIgnoreCase);
    private List<MessageTemplateLookupDto> _templateItems = new();
    private Dictionary<string, List<MessageTemplateLookupDto>> _templatesByChannel = new(StringComparer.OrdinalIgnoreCase);

    private List<HelpDeskProjectListDto> _projects = new();
    private List<LiveChatInboxConfigDto> _inboxes = new();
    private Guid? _selectedProjectId;
    private Guid? _selectedInboxId;
    private LiveChatInboxConfigDto? _selectedInbox;
    private string _selectedInboxName = string.Empty;
    private string _selectedEmbedToken = string.Empty;

    protected static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
    }

    public bool IsSaving => IsOperationLoading(LoadingKeys.Save);

    public bool HasUnsavedChanges => _edits.HasUnsavedChanges;

    public event Action? EditStateChanged
    {
        add => _edits.Changed += value;
        remove => _edits.Changed -= value;
    }

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        _edits.Observe();
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        await LoadAsync();
    }

    protected virtual async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _settings = await InvitationSettings.GetAsync();
            _expirationDays = _settings.ExpirationDays < 1
                ? ContactsConsts.DefaultInvitationExpirationDays
                : _settings.ExpirationDays;
            _channelOptions = _settings.AvailableChannels?.ToList() ?? new List<InvitationChannelOptionDto>();
            _selectedChannels = ParseSelectedChannels(_settings.Channels, _channelOptions);
            _channelTemplates = new Dictionary<string, string>(
                _settings.ChannelTemplates ?? new Dictionary<string, string>(),
                StringComparer.OrdinalIgnoreCase);
            EnsureChannelTemplateDefaults(_settings.TemplateName);
            await LoadTemplateItemsAsync();
            await LoadProjectsAsync();
            _selectedProjectId = _settings.HelpDeskProjectId;
            await LoadInboxesAsync(_selectedProjectId);
            _selectedInboxId = _settings.LiveChatInboxId;
            ApplySelectedInbox();
            UpdatePublicUrl(_selectedInbox?.EmbedToken);
            _loaded = true;
            _edits.Capture();
        }, LoadingKeys.Load);
    }

    public virtual Task SaveAsync()
    {
        if (_settings == null)
        {
            return Task.CompletedTask;
        }

        return ExecuteWithLoadingAsync(async () =>
        {
            await PersistAsync();
            await Message.SuccessAsync(L["InvitationSettingsSaved"]);
        }, LoadingKeys.Save);
    }

    public Task<bool> TrySaveAsync()
    {
        if (!_loaded || _settings == null || !_edits.HasUnsavedChanges)
        {
            return Task.FromResult(true);
        }

        return TrySaveQuietlyAsync(PersistAsync, LoadingKeys.Save);
    }

    public async Task DiscardAsync()
    {
        ClearSaveFieldErrors();
        _edits.Restore();
        await LoadInboxesAsync(_selectedProjectId);
        ApplySelectedInbox();
        UpdatePublicUrl(_selectedInbox?.EmbedToken);
        await InvokeAsync(StateHasChanged);
    }

    private async Task PersistAsync()
    {
        if (_settings == null)
        {
            return;
        }

        EnsureChannelTemplateDefaults(_settings.TemplateName);

        var input = new UpdateContactInvitationSettingsDto
        {
            Enabled = _settings.Enabled,
            Channels = string.Join(",", _selectedChannels),
            ExpirationDays = _expirationDays < 1
                ? ContactsConsts.DefaultInvitationExpirationDays
                : _expirationDays,
            TemplateName = ResolvePrimaryTemplate(_settings.TemplateName),
            ChannelTemplates = BuildChannelTemplatesForSave(_settings.TemplateName),
            AcceptUrlTemplate = _settings.AcceptUrlTemplate,
            HelpDeskProjectId = _selectedProjectId,
            LiveChatInboxId = _selectedInboxId
        };

        _settings = await InvitationSettings.UpdateAsync(input);
        _expirationDays = _settings.ExpirationDays < 1
            ? ContactsConsts.DefaultInvitationExpirationDays
            : _settings.ExpirationDays;
        _channelOptions = _settings.AvailableChannels?.ToList() ?? new List<InvitationChannelOptionDto>();
        _selectedChannels = ParseSelectedChannels(_settings.Channels, _channelOptions);
        _channelTemplates = new Dictionary<string, string>(
            _settings.ChannelTemplates ?? new Dictionary<string, string>(),
            StringComparer.OrdinalIgnoreCase);
        EnsureChannelTemplateDefaults(_settings.TemplateName);
        await LoadTemplateItemsAsync();
        _selectedProjectId = _settings.HelpDeskProjectId;
        await LoadInboxesAsync(_selectedProjectId);
        _selectedInboxId = _settings.LiveChatInboxId;
        ApplySelectedInbox();
        UpdatePublicUrl(_selectedInbox?.EmbedToken);
        _edits.Capture();
    }

    private InvitationEditorState ReadEditorState()
    {
        return new InvitationEditorState
        {
            Enabled = _settings?.Enabled ?? false,
            ExpirationDays = _expirationDays,
            Channels = _selectedChannels.ToList(),
            Templates = new Dictionary<string, string>(_channelTemplates, StringComparer.OrdinalIgnoreCase),
            AcceptUrlTemplate = _settings?.AcceptUrlTemplate,
            ProjectId = _selectedProjectId,
            InboxId = _selectedInboxId
        };
    }

    private void WriteEditorState(InvitationEditorState? value)
    {
        if (value == null || _settings == null)
        {
            return;
        }

        _settings.Enabled = value.Enabled;
        _expirationDays = value.ExpirationDays < 1
            ? ContactsConsts.DefaultInvitationExpirationDays
            : value.ExpirationDays;
        _selectedChannels = value.Channels ?? new List<string>();
        _channelTemplates = new Dictionary<string, string>(
            value.Templates ?? new Dictionary<string, string>(),
            StringComparer.OrdinalIgnoreCase);
        _settings.Channels = string.Join(",", _selectedChannels);
        _settings.ChannelTemplates = new Dictionary<string, string>(_channelTemplates, StringComparer.OrdinalIgnoreCase);
        _settings.AcceptUrlTemplate = value.AcceptUrlTemplate;
        _selectedProjectId = value.ProjectId;
        _selectedInboxId = value.InboxId;
    }

    protected virtual async Task LoadProjectsAsync()
    {
        var result = await ProjectAppService.GetListAsync(new GetHelpDeskProjectsInput
        {
            MaxResultCount = 200,
            SkipCount = 0,
            IsActive = true
        });

        _projects = result.Items.ToList();
    }

    protected virtual async Task LoadInboxesAsync(Guid? projectId)
    {
        _inboxes = new List<LiveChatInboxConfigDto>();
        _selectedInbox = null;

        if (!projectId.HasValue || projectId == Guid.Empty)
        {
            return;
        }

        var result = await InboxAppService.GetListByProjectAsync(projectId.Value, includeInactive: false);
        _inboxes = result.Items.ToList();
    }

    protected virtual void ApplySelectedInbox()
    {
        if (!_selectedInboxId.HasValue || _selectedInboxId == Guid.Empty)
        {
            _selectedInbox = null;
            _selectedInboxName = string.Empty;
            _selectedEmbedToken = string.Empty;
            return;
        }

        _selectedInbox = _inboxes.FirstOrDefault(i => i.Id == _selectedInboxId.Value);
        if (_selectedInbox == null &&
            _settings?.OnboardingInbox != null &&
            _settings.OnboardingInbox.Id == _selectedInboxId.Value)
        {
            _selectedInbox = new LiveChatInboxConfigDto
            {
                Id = _settings.OnboardingInbox.Id,
                ProjectId = _settings.OnboardingInbox.ProjectId,
                Name = _settings.OnboardingInbox.Name,
                Slug = _settings.OnboardingInbox.Slug,
                IsActive = _settings.OnboardingInbox.IsActive,
                EmbedToken = _settings.OnboardingInbox.EmbedToken
            };
        }

        _selectedInboxName = _selectedInbox?.Name ?? string.Empty;
        // Only the selected inbox token is shown; list APIs are already tenant-scoped.
        _selectedEmbedToken = _selectedInbox?.EmbedToken ?? string.Empty;
    }

    protected virtual async Task OnProjectChangedAsync(Guid? projectId)
    {
        _selectedProjectId = projectId;
        _selectedInboxId = null;
        _selectedInbox = null;
        _selectedInboxName = string.Empty;
        _selectedEmbedToken = string.Empty;
        _publicPageUrl = string.Empty;
        await LoadInboxesAsync(projectId);
    }

    protected virtual Task OnInboxChangedAsync(Guid? inboxId)
    {
        _selectedInboxId = inboxId;
        ApplySelectedInbox();
        UpdatePublicUrl(_selectedInbox?.EmbedToken);
        return Task.CompletedTask;
    }

    protected virtual async Task OpenHelpDeskInboxSettingsAsync()
    {
        if (!_selectedProjectId.HasValue || _selectedProjectId == Guid.Empty)
        {
            return;
        }

        // Prefer the inbox editor (embed / «جاسازی» tab) when an inbox is bound.
        var path = _selectedInboxId is Guid inboxId && inboxId != Guid.Empty
            ? $"/panel/admin/helpdesk/projects/{_selectedProjectId.Value:D}/livechat/inboxes/{inboxId:D}"
            : $"/panel/admin/helpdesk/projects/{_selectedProjectId.Value:D}/settings";
        var url = NavigationManager.ToAbsoluteUri(path).ToString();

        await JsRuntime.InvokeVoidAsync("open", url, "_blank");
    }

    protected virtual Task OnChannelsChangedAsync(IReadOnlyList<string> values)
    {
        var available = _channelOptions
            .Where(c => c.IsAvailable)
            .Select(c => c.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        _selectedChannels = values
            .Where(v => available.Contains(v))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (_settings != null)
        {
            _settings.Channels = string.Join(",", _selectedChannels);
            EnsureChannelTemplateDefaults(_settings.TemplateName);
        }

        return Task.CompletedTask;
    }

    protected virtual async Task LoadTemplateItemsAsync()
    {
        var result = await TemplateAppService.GetLookupListAsync(new GetTemplatesForLookupInput
        {
            MaxResultCount = 200,
            SkipCount = 0
        });

        _templateItems = result.Items.ToList();
        _templatesByChannel = _templateItems
            .GroupBy(t => MapMessageChannelToNotificationChannel(t.Channel), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.GroupBy(t => t.TemplateKey, StringComparer.Ordinal)
                    .Select(x => x.First())
                    .ToList(),
                StringComparer.OrdinalIgnoreCase);

        foreach (var templateKey in _channelTemplates.Values.Distinct(StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(templateKey))
            {
                continue;
            }

            if (_templateItems.All(t => !string.Equals(t.TemplateKey, templateKey, StringComparison.Ordinal)))
            {
                _templateItems.Insert(0, new MessageTemplateLookupDto { TemplateKey = templateKey });
            }
        }
    }

    protected virtual IEnumerable<MessageTemplateLookupDto> GetTemplatesForChannel(string channelName)
    {
        if (_templatesByChannel.TryGetValue(channelName, out var channelTemplates) && channelTemplates.Count > 0)
        {
            var selected = GetChannelTemplate(channelName);
            if (!string.IsNullOrWhiteSpace(selected) &&
                channelTemplates.All(t => !string.Equals(t.TemplateKey, selected, StringComparison.Ordinal)))
            {
                return channelTemplates
                    .Prepend(new MessageTemplateLookupDto { TemplateKey = selected })
                    .ToList();
            }

            return channelTemplates;
        }

        return _templateItems;
    }

    protected virtual string? GetChannelTemplate(string channelName)
    {
        if (_channelTemplates.TryGetValue(channelName, out var template))
        {
            return string.IsNullOrWhiteSpace(template) ? null : template;
        }

        return null;
    }

    protected virtual Guid? GetSelectedTemplateId(string channelName)
    {
        var templateKey = GetChannelTemplate(channelName);
        if (string.IsNullOrWhiteSpace(templateKey))
        {
            return null;
        }

        var match = GetTemplatesForChannel(channelName)
            .FirstOrDefault(t =>
                string.Equals(t.TemplateKey, templateKey, StringComparison.Ordinal) &&
                t.Id != Guid.Empty);

        return match?.Id;
    }

    protected virtual async Task OpenTemplateEditorAsync(Guid? templateId)
    {
        if (templateId == null || templateId == Guid.Empty)
        {
            return;
        }

        var url = NavigationManager.ToAbsoluteUri(
            $"/panel/admin/communications/providers/templates/{templateId.Value:D}/edit").ToString();

        await JsRuntime.InvokeVoidAsync("open", url, "_blank");
    }

    protected virtual Task OnChannelTemplateChangedAsync(string channelName, string? templateKey)
    {
        if (string.IsNullOrWhiteSpace(channelName))
        {
            return Task.CompletedTask;
        }

        // Allow empty while searching/clearing; save will fall back to default if still empty.
        _channelTemplates[channelName] = templateKey?.Trim() ?? string.Empty;

        if (_settings != null)
        {
            _settings.ChannelTemplates = new Dictionary<string, string>(_channelTemplates, StringComparer.OrdinalIgnoreCase);
        }

        return Task.CompletedTask;
    }

    protected virtual void EnsureChannelTemplateDefaults(string? fallbackTemplateName)
    {
        var fallback = string.IsNullOrWhiteSpace(fallbackTemplateName)
            ? InvitationChannelTemplatesHelper.DefaultTemplateName
            : fallbackTemplateName.Trim();

        foreach (var channel in _selectedChannels)
        {
            // Only seed a default when the channel has never been configured.
            if (!_channelTemplates.ContainsKey(channel))
            {
                _channelTemplates[channel] = fallback;
            }
        }
    }

    protected virtual Dictionary<string, string> BuildChannelTemplatesForSave(string? fallbackTemplateName)
    {
        var fallback = string.IsNullOrWhiteSpace(fallbackTemplateName)
            ? InvitationChannelTemplatesHelper.DefaultTemplateName
            : fallbackTemplateName.Trim();

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var channel in _selectedChannels)
        {
            result[channel] = string.IsNullOrWhiteSpace(GetChannelTemplate(channel))
                ? fallback
                : GetChannelTemplate(channel)!;
        }

        return result;
    }

    protected virtual string ResolvePrimaryTemplate(string? fallbackTemplateName)
    {
        if (_selectedChannels.Count > 0)
        {
            var selected = GetChannelTemplate(_selectedChannels[0]);
            if (!string.IsNullOrWhiteSpace(selected))
            {
                return selected;
            }
        }

        return string.IsNullOrWhiteSpace(fallbackTemplateName)
            ? InvitationChannelTemplatesHelper.DefaultTemplateName
            : fallbackTemplateName.Trim();
    }

    protected static string MapMessageChannelToNotificationChannel(MessageChannel channel) => channel switch
    {
        MessageChannel.Email => "Email",
        MessageChannel.SMS => "Sms",
        MessageChannel.Voice => "Voice",
        MessageChannel.Push => "InApp",
        _ => channel.ToString()
    };

    protected virtual string GetTemplateDisplayName(MessageTemplateLookupDto template) =>
        MessageTemplateLocalizationHelper.ResolveDisplayName(SufiComLocalizer, template.TemplateKey);

    protected virtual string? GetTemplateDescription(MessageTemplateLookupDto template) =>
        MessageTemplateLocalizationHelper.ResolveDescription(SufiComLocalizer, template.TemplateKey, template.Description);

    protected static IReadOnlyList<string> ParseSelectedChannels(
        string? channels,
        IReadOnlyList<InvitationChannelOptionDto> options)
    {
        if (string.IsNullOrWhiteSpace(channels))
        {
            return Array.Empty<string>();
        }

        var available = options
            .Where(c => c.IsAvailable)
            .Select(c => c.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return channels
            .Split(',', ';')
            .Select(p => p.Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p) && available.Contains(p))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    protected virtual void UpdatePublicUrl(string? embedToken)
    {
        var template = _settings?.PublicChatUrlTemplate;
        if (string.IsNullOrWhiteSpace(template) || string.IsNullOrWhiteSpace(embedToken))
        {
            _publicPageUrl = string.Empty;
            return;
        }

        _publicPageUrl = template.Replace(
            "{EmbedToken}",
            Uri.EscapeDataString(embedToken),
            StringComparison.OrdinalIgnoreCase);
    }

    private sealed class InvitationEditorState
    {
        public bool Enabled { get; set; }

        public int ExpirationDays { get; set; }

        public List<string> Channels { get; set; } = new();

        public Dictionary<string, string> Templates { get; set; } = new();

        public string? AcceptUrlTemplate { get; set; }

        public Guid? ProjectId { get; set; }

        public Guid? InboxId { get; set; }
    }
}
