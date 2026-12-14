using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages.Admin;

[Authorize(ChatPermissions.Settings.Manage)]
public partial class ChatSettingsPage : ChatComponentBase, IEditableSettingGroup
{
    private readonly SettingGroupEditor<ChatSettingsDto> _edits;
    private bool _loaded;

    public ChatSettingsPage()
    {
        _edits = new SettingGroupEditor<ChatSettingsDto>(() => Settings, value => Settings = value ?? new ChatSettingsDto());
    }

    protected IChatSettingsAppService SettingsAppService => LazyGetRequiredService(ref _settingsAppService);
    private IChatSettingsAppService? _settingsAppService;

    protected ChatSettingsDto Settings { get; set; } = new();

    protected string ActiveGroup { get; set; } = "attachments";

    protected sealed record TierEditor(string LabelKey, string HintKey, ChatUsageTierSettingsDto Dto);

    protected IReadOnlyList<TierEditor> TierEditors => new[]
    {
        new TierEditor("Tier:PublicAnonymous", "Tier:PublicAnonymous:Hint", Settings.PublicAnonymous),
        new TierEditor("Tier:PublicAuthenticated", "Tier:PublicAuthenticated:Hint", Settings.PublicAuthenticated),
        new TierEditor("Tier:Internal", "Tier:Internal:Hint", Settings.Internal)
    };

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
        if (CurrentTenant.Id.HasValue)
        {
            ActiveGroup = "general";
        }

        await LoadAsync();
    }

    protected virtual async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            Settings = await SettingsAppService.GetAsync();
            _loaded = true;
            _edits.Capture();
        }, LoadingKeys.Load);
    }

    public virtual Task SaveAsync()
    {
        return ExecuteWithLoadingAsync(async () =>
        {
            await PersistAsync();
            await Message.SuccessAsync(L["SettingsSavedSuccessfully"]);
        }, LoadingKeys.Save);
    }

    public Task<bool> TrySaveAsync()
    {
        if (!_loaded || !_edits.HasUnsavedChanges)
        {
            return Task.FromResult(true);
        }

        return TrySaveQuietlyAsync(PersistAsync, LoadingKeys.Save);
    }

    public Task DiscardAsync()
    {
        ClearSaveFieldErrors();
        _edits.Restore();
        return InvokeAsync(StateHasChanged);
    }

    private async Task PersistAsync()
    {
        await SettingsAppService.UpdateAsync(new UpdateChatSettingsInput
        {
            PublicAnonymous = Settings.PublicAnonymous,
            PublicAuthenticated = Settings.PublicAuthenticated,
            Internal = Settings.Internal,
            AiEnabled = Settings.AiEnabled,
            AiUsageGuardEnabled = Settings.AiUsageGuardEnabled,
            MaxRepliesPerSession = Settings.MaxRepliesPerSession,
            MaxTokensPerSession = Settings.MaxTokensPerSession,
            MaxTokensPerTenantPerDay = Settings.MaxTokensPerTenantPerDay,
            MaxAnonymousAiSessionsPerHour = Settings.MaxAnonymousAiSessionsPerHour,
            InboxAssistantAccessRules = Settings.InboxAssistantAccessRules,
            Attachments = Settings.Attachments
        });

        Settings = await SettingsAppService.GetAsync();
        _edits.Capture();
    }

    protected bool IsFileTypeAllowed(ChatAttachmentAllowedFileTypes type)
    {
        return Settings.Attachments.AllowedFileTypes.HasFlag(type);
    }

    protected void SetFileTypeAllowed(ChatAttachmentAllowedFileTypes type, bool enabled)
    {
        if (enabled)
        {
            Settings.Attachments.AllowedFileTypes |= type;
        }
        else
        {
            Settings.Attachments.AllowedFileTypes &= ~type;
        }
    }

    protected bool IsInboxAssistantSelected(string key)
    {
        return FindInboxAssistantAccessRule(key) != null;
    }

    protected void SetInboxAssistantSelected(string key, bool enabled)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        if (enabled)
        {
            if (FindInboxAssistantAccessRule(key) == null)
            {
                Settings.InboxAssistantAccessRules.Add(new ChatInboxAssistantAccessRuleDto
                {
                    Key = key
                });
            }

            return;
        }

        Settings.InboxAssistantAccessRules.RemoveAll(item =>
            string.Equals(item.Key, key, StringComparison.Ordinal));
    }

    protected IReadOnlyList<Guid> GetInboxAssistantRoleIds(string key)
    {
        return FindInboxAssistantAccessRule(key)?.RoleIds
               ?? new List<Guid>();
    }

    protected void SetInboxAssistantRoleIds(string key, IReadOnlyList<Guid> roleIds)
    {
        var rule = FindInboxAssistantAccessRule(key);
        if (rule == null)
        {
            return;
        }

        rule.RoleIds = roleIds
            .Where(roleId => roleId != Guid.Empty)
            .Distinct()
            .ToList();
    }

    protected bool IsRoleUnavailable(ChatRoleOptionDto role)
    {
        return !role.IsAvailable;
    }

    protected string GetRoleDisplayName(ChatRoleOptionDto role)
    {
        return role.IsAvailable
            ? role.Name
            : L["InboxAssistants:UnavailableRole", role.Name].Value;
    }

    protected ChatInboxAssistantAccessRuleDto? FindInboxAssistantAccessRule(string key)
    {
        return Settings.InboxAssistantAccessRules.FirstOrDefault(item =>
            string.Equals(item.Key, key, StringComparison.Ordinal));
    }
}
