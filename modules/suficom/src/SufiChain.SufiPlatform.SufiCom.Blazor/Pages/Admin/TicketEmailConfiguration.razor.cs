using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using SufiChain.SufiPlatform.SufiCom.Permissions;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

[Authorize(SufiComPermissions.Admin.Configuration.Manage)]
public partial class TicketEmailConfiguration : SufiComComponentBase, IEditableSettingGroup
{
    private readonly SettingGroupEditor<EmailEditorState> _edits;
    private bool _loaded;
    private string _section = "general";

    public TicketEmailConfiguration()
    {
        _edits = new SettingGroupEditor<EmailEditorState>(ReadEditorState, WriteEditorState);
    }

    [Inject] protected ITicketEmailConfigurationAppService ConfigurationService { get; set; } = default!;

    protected TicketEmailConfigurationDto Settings { get; set; } = new();

    protected string ProjectIdText
    {
        get => Settings.ProjectId?.ToString("D") ?? string.Empty;
        set => Settings.ProjectId = Guid.TryParse(value, out var id) ? id : null;
    }

    protected string? InboundPassword { get; set; }

    protected string? SmtpPassword { get; set; }

    protected string TestRecipientAddress { get; set; } = string.Empty;

    protected EmailChannelTestResultDto? InboundTestResult { get; set; }

    protected EmailChannelTestResultDto? OutboundTestResult { get; set; }

    protected static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
        public const string TestInbound = "test-inbound";
        public const string TestOutbound = "test-outbound";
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

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await LoadAsync();
        }
    }

    protected virtual Task LoadAsync() => ExecuteWithLoadingAsync(async () =>
    {
        Settings = await ConfigurationService.GetAsync();
        InboundPassword = null;
        SmtpPassword = null;
        TestRecipientAddress = Settings.EffectiveFromAddress ?? string.Empty;
        _loaded = true;
        _edits.Capture();
    }, LoadingKeys.Load);

    public virtual Task SaveAsync() => ExecuteWithLoadingAsync(async () =>
    {
        await PersistAsync();
        await Notify.SuccessAsync(L["Message:TicketEmailConfigurationSaved"]);
    }, LoadingKeys.Save);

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
        await ConfigurationService.UpdateAsync(BuildUpdateInput());
        Settings = await ConfigurationService.GetAsync();
        InboundPassword = null;
        SmtpPassword = null;
        TestRecipientAddress = Settings.EffectiveFromAddress ?? string.Empty;
        _edits.Capture();
    }

    private EmailEditorState ReadEditorState() => new()
    {
        Settings = Settings,
        InboundPassword = InboundPassword,
        SmtpPassword = SmtpPassword
    };

    private void WriteEditorState(EmailEditorState? value)
    {
        var state = value ?? new EmailEditorState();
        Settings = state.Settings ?? new TicketEmailConfigurationDto();
        InboundPassword = state.InboundPassword;
        SmtpPassword = state.SmtpPassword;
    }

    private sealed class EmailEditorState
    {
        public TicketEmailConfigurationDto Settings { get; set; } = new();

        public string? InboundPassword { get; set; }

        public string? SmtpPassword { get; set; }
    }

    protected virtual Task TestInboundAsync() => ExecuteWithLoadingAsync(async () =>
    {
        // Test what is on the form: save first, then test the stored values (sufi-chain#458).
        await ConfigurationService.UpdateAsync(BuildUpdateInput());
        InboundTestResult = await ConfigurationService.TestInboundAsync();
        if (InboundTestResult.Success)
        {
            await Notify.SuccessAsync(InboundTestResult.Message);
        }
        else
        {
            await Notify.ErrorAsync(InboundTestResult.Message);
        }
    }, LoadingKeys.TestInbound);

    protected virtual Task TestOutboundAsync() => ExecuteWithLoadingAsync(async () =>
    {
        await ConfigurationService.UpdateAsync(BuildUpdateInput());
        OutboundTestResult = await ConfigurationService.TestOutboundAsync(new TestOutboundEmailChannelInput
        {
            RecipientAddress = TestRecipientAddress
        });

        if (OutboundTestResult.Success)
        {
            await Notify.SuccessAsync(OutboundTestResult.Message);
        }
        else
        {
            await Notify.ErrorAsync(OutboundTestResult.Message);
        }
    }, LoadingKeys.TestOutbound);

    protected virtual UpdateTicketEmailConfigurationInput BuildUpdateInput()
    {
        return new UpdateTicketEmailConfigurationInput
        {
            Enabled = Settings.Enabled,
            InboundEnabled = Settings.InboundEnabled,
            UsePlatformSmtp = Settings.UsePlatformSmtp,
            DefaultFromAddress = Settings.DefaultFromAddress,
            ReplyToAddress = Settings.ReplyToAddress,
            InboundProtocol = Settings.InboundProtocol,
            InboundHost = Settings.InboundHost,
            InboundPort = Settings.InboundPort,
            InboundUseSsl = Settings.InboundUseSsl,
            InboundUserName = Settings.InboundUserName,
            InboundPassword = InboundPassword,
            SmtpHost = Settings.SmtpHost,
            SmtpPort = Settings.SmtpPort,
            SmtpUseSsl = Settings.SmtpUseSsl,
            SmtpUserName = Settings.SmtpUserName,
            SmtpPassword = SmtpPassword,
            ProjectId = Settings.ProjectId
        };
    }

    protected virtual string FormatTestedAt(DateTime testedAt)
    {
        return Clock.ConvertToUserTime(testedAt).ToString("g", System.Globalization.CultureInfo.CurrentCulture);
    }
}
