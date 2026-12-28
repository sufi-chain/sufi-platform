using Microsoft.AspNetCore.Components;

using Microsoft.Extensions.Localization;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiCom;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiForms.Hooshvare;

using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

using Volo.Abp;

using Volo.Abp.ExceptionHandling;



namespace SufiChain.SufiPlatform.SufiForms.Blazor.Components;



public partial class FormCreateWizard : SufiFormsComponentBase, IAsyncDisposable

{

    [Inject] protected IChatHubClientService ProgressHub { get; set; } = default!;

    private ChatTurnProgressSubscription? _progressSubscription;

    private bool _disposed;

    [Inject] protected IFormCreatorAppService Creator { get; set; } = default!;

    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    private IHooshvareCatalogAppService? _hooshvareCatalog;
    protected IHooshvareCatalogAppService? HooshvareCatalog
    {
        get => LazyGetService(ref _hooshvareCatalog);
        set => _hooshvareCatalog = value;
    }

    [Inject] protected IChatComposerCapabilitiesAppService ComposerCapabilities { get; set; } = default!;

    [Inject] protected IStringLocalizerFactory LocalizerFactory { get; set; } = default!;

    [Parameter] public bool Open { get; set; }

    [Parameter] public EventCallback<FormDefinitionDto> Created { get; set; }



    protected ChatMessengerState Messenger { get; } = new();

    protected int Step { get; set; }

    protected bool Busy { get; set; }

    protected bool LoadingCatalog { get; set; } = true;

    protected bool RailPinned { get; set; }

    protected HooshvareCatalogItemDto? Hooshvare { get; set; }

    protected Guid? ModelConfigurationId { get; set; }

    protected Guid? ComposerSessionId { get; set; }

    protected IReadOnlyList<string> ShortcutPrompts { get; set; } = Array.Empty<string>();

    protected bool ProposalReady { get; set; }

    protected string Proposal { get; set; } = string.Empty;

    protected string? ReplyPreview { get; set; }

    protected FormDefinitionDto? CreatedForm { get; set; }

    protected bool BuildFailed { get; private set; }

    protected string? BuildError { get; private set; }

    protected bool HasUserMessages => Messenger.Messages.Any(m => m.SenderKind == ChatMessageSenderKind.Operator);

    private bool _wasOpen;

    protected ElementReference StepContent;

    private int _renderedStep;



    protected override async Task OnAfterRenderAsync(bool firstRender)

    {

        await base.OnAfterRenderAsync(firstRender);

        if (Open && !LoadingCatalog && Hooshvare != null && _renderedStep != Step)

        {

            _renderedStep = Step;

            await StepContent.FocusAsync(preventScroll: true);

        }

    }



    protected override async Task OnParametersSetAsync()

    {

        var opening = Open && !_wasOpen;

        _wasOpen = Open;

        if (opening)

        {

            LoadingCatalog = true;

            Step = 0;

            Proposal = string.Empty;

            ReplyPreview = null;

            CreatedForm = null;

            ProposalReady = false;

            Hooshvare = null;

            ModelConfigurationId = null;

            ComposerSessionId = null;

            ShortcutPrompts = Array.Empty<string>();

            Messenger.ComposerCapabilities = null;

            Messenger.Messages.Clear();

            Messenger.ClearDraft();

            Messenger.ClearAiProgress();

            SetBusy(true);

            try

            {

                var catalog = HooshvareCatalog;
                if (catalog == null)
                {
                    return;
                }

                Hooshvare = await catalog.GetByKeyAsync(SufiFormsHooshvareKeys.FormCreator);

                if (Hooshvare == null || Hooshvare.WorkspaceId == Guid.Empty)
                {
                    Hooshvare = null;
                    return;
                }

                Messenger.ComposerCapabilities = new ChatComposerCapabilitiesDto

                {

                    CanUseRichComposer = Hooshvare.AllowComposerEmoji

                };

                ShortcutPrompts = HooshvareShortcutPromptsDocument.Resolve(Hooshvare.ShortcutPromptsJson,

                    System.Globalization.CultureInfo.CurrentUICulture.Name, LocalizerFactory);

                // Keep text creation available if chat permissions or upload configuration fail.

                try

                {

                    var storedSession = ReadStoredCreatorSession();

                    if (storedSession.HasValue)

                    {

                        ComposerSessionId = storedSession;

                        await RestoreComposerTranscriptAsync(storedSession.Value);

                    }

                    if (Hooshvare.AllowComposerAudio || Hooshvare.AllowComposerAttachment || Hooshvare.AllowComposerContext)

                    {

                        var capabilities = await ComposerCapabilities.GetAsync(ComposerSessionId);

                        capabilities.CanRecordVoice &= Hooshvare.AllowComposerAudio;

                        capabilities.CanAttachFiles &= Hooshvare.AllowComposerAttachment;

                        capabilities.CanShareLocation = capabilities.CanPickFromGallery = false;

                        capabilities.AllowedFileTypes &= ChatAttachmentAllowedFileTypes.Image | ChatAttachmentAllowedFileTypes.Audio;

                        capabilities.CanAttachFiles &= capabilities.AllowedFileTypes != ChatAttachmentAllowedFileTypes.None;

                        Messenger.ComposerCapabilities = capabilities;

                    }

                }

                catch (Exception exception)

                {

                    Logger.LogWarning(exception, "Could not initialize the form creator composer.");

                    await Message.WarnAsync(L["Forms.Creator.ComposerUnavailable"]);

                }

            }

            catch (Exception exception) when (exception is Volo.Abp.Authorization.AbpAuthorizationException

                || exception is IHasErrorCode { Code: "AIHooshvare:HooshvareNotFound" or "AIHooshvare:HooshvareDisabled"

                    or "Volo.FeatureManagement:FeatureIsNotEnabled" })

            {

                // Creation remains available without access to an enabled form hooshvare.

                Hooshvare = null;

            }

            catch (Exception exception)

            {

                Hooshvare = null;

                Logger.LogWarning(exception, "Could not load the form creator hooshvare catalog.");

                await Message.ErrorAsync(L["Forms.Creator.ReplyFailed"]);

            }

            finally { LoadingCatalog = false; SetBusy(false); }

        }

    }



    protected void UseManualCreate()
    {
        if (!Busy)
        {
            Hooshvare = null;
        }
    }

    protected void Back() { if (!Busy) Step = 0; }

    protected void OnProposalChanged(string value)

    {

        if (!Busy) { Proposal = value; ProposalReady = !string.IsNullOrWhiteSpace(value); }

    }

    protected void DismissReply() => ReplyPreview = null;

    protected void OpenConversation() => RailPinned = true;

    protected void SelectShortcut(string prompt)

    {

        if (Busy) return;

        Messenger.DraftMessage = prompt;

        Messenger.NotifyStateChanged();

    }

    protected void OnModelChanged(Guid? id)

    {

        if (!Busy) ModelConfigurationId = id;

    }



    protected Task SendAsync(ChatComposerSendRequest request) => ConverseAsync(request.Body, Step == 1, false, request.AttachmentFileIds);



    protected Task ReviewAsync()

    {

        if (Busy) return Task.CompletedTask;

        if (ProposalReady && !string.IsNullOrWhiteSpace(Proposal))

        {

            Step = 1;

            return Task.CompletedTask;

        }

        return ConverseAsync(string.Empty, true, true);

    }



    protected Task OnStepChangedAsync(int step)

    {

        // Headers cannot confirm a build or change the active view during a request.

        if (!Busy && CreatedForm == null && Step < 2 && step == 0)

            Step = 0;

        return Task.CompletedTask;

    }



    private async Task ConverseAsync(string message, bool prepareProposal, bool advance, List<Guid>? attachmentFileIds = null)

    {

        attachmentFileIds = attachmentFileIds?.ToList() ?? new List<Guid>();

        await EnsureComposerSessionForTurnAsync();

        var reviewFromHistory = prepareProposal && string.IsNullOrWhiteSpace(message) && attachmentFileIds.Count == 0;

        if (Busy || (!reviewFromHistory && string.IsNullOrWhiteSpace(message) && attachmentFileIds.Count == 0)) return;

        if (string.IsNullOrWhiteSpace(message) && !reviewFromHistory) message = L["Forms.Creator.AttachmentRequest"];

        var previousProposalReady = ProposalReady;

        ProposalReady = false;

        var history = Messenger.Messages.Select(m => new FormCreatorMessageDto

            { IsAssistant = m.SenderKind == ChatMessageSenderKind.Assistant, Content = m.Body,

                AttachmentFileIds = m.AttachmentFileIds.ToList() }).ToList();

        var addedUserTurn = !reviewFromHistory;

        if (addedUserTurn)

        {

            AddMessage(message, ChatMessageSenderKind.Operator);

            Messenger.Messages[^1].AttachmentFileIds = attachmentFileIds;

            Messenger.ClearDraft();

        }

        SetBusy(true);

        try

        {

            await StartProgressAsync();

            var reply = await Creator.ConverseAsync(new FormCreatorConversationInput

            {

                Message = message, History = history, Proposal = Proposal, PrepareProposal = prepareProposal,

                ModelConfigurationId = ModelConfigurationId, SessionId = ComposerSessionId,

                ProgressTurnId = _progressSubscription?.TurnId,

                AttachmentFileIds = attachmentFileIds

            }).WaitAsync(CreatorClientTimeout);

            if (_disposed) return;

            if (reviewFromHistory && string.IsNullOrWhiteSpace(reply.Proposal))

            {

                await Message.WarnAsync(DescribeMissing(reply.Missing));

            }

            else

            {

                if (!string.IsNullOrWhiteSpace(reply.Message))

                    AddMessage(reply.Message, ChatMessageSenderKind.Assistant);

                ReplyPreview = reply.Message;

                if (!string.IsNullOrWhiteSpace(reply.Proposal))

                {

                    Proposal = reply.Proposal;

                    ProposalReady = true;

                    if (advance) Step = 1;

                }

                else if (advance)

                    await Message.WarnAsync(DescribeMissing(reply.Missing));

            }

        }

        catch (Exception exception)

        {

            ProposalReady = previousProposalReady;

            if (_disposed) return;

            var replyError = exception is BusinessException

                { Code: "SufiForms:CreatorResponseInterrupted" or "SufiForms:CreatorResponseTimedOut" or "SufiForms:CreatorInvalidReply" };

            // Preserve the prompt for an explicit retry, without duplicating it in history.

            if (addedUserTurn && Messenger.Messages.Count > 0)

            {

                Messenger.Messages.RemoveAt(Messenger.Messages.Count - 1);

                Messenger.DraftMessage = message;

                Messenger.DraftAttachmentFileIds = attachmentFileIds;

            }

            if (exception is TimeoutException)

                await Message.ErrorAsync(L["SufiForms:CreatorResponseTimedOut"]);

            else if (replyError)

                await Message.ErrorAsync(L[((BusinessException)exception).Code!]);

            else

            {

                Logger.LogWarning(exception, "Form creator conversation failed.");

                await Message.ErrorAsync(L["Forms.Creator.ReplyFailed"]);

            }

        }

        finally { await StopProgressAsync(); SetBusy(false); }

    }



    protected async Task BuildAsync()

    {

        if (Busy || !ProposalReady || CreatedForm != null || string.IsNullOrWhiteSpace(Proposal)) return;

        BuildFailed = false;

        BuildError = null;

        Step = 2;

        SetBusy(true);

        try

        {

            await StartProgressAsync();

            CreatedForm = await Creator.BuildAsync(new FormCreatorBuildInput

                { Proposal = Proposal, Confirmed = true, ModelConfigurationId = ModelConfigurationId,

                    ProgressTurnId = _progressSubscription?.TurnId }).WaitAsync(BuildClientTimeout);

        }

        catch (Exception exception)

        {

            Step = 1;

            if (_disposed) return;

            var code = exception is BusinessException business

                && business.Code is "SufiForms:CreatorResponseInterrupted" or "SufiForms:CreatorResponseTimedOut"

                    or "SufiForms:CreatorNoDefinition" or "SufiForms:CreatorInvalidDefinition"

                ? business.Code

                : exception is TimeoutException ? "SufiForms:CreatorResponseTimedOut" : null;

            BuildFailed = true;

            BuildError = code == null ? L["Forms.Creator.BuildFailed"] : L[code];

            if (code == null)

                Logger.LogWarning(exception, "Form creator build failed.");

            await Message.ErrorAsync(BuildError);

        }

        finally { await StopProgressAsync(); SetBusy(false); }

        if (!_disposed && CreatedForm != null) await Created.InvokeAsync(CreatedForm);

    }



    protected void OpenDesigner()

    {

        if (CreatedForm != null) Navigation.NavigateTo($"/panel/admin/forms/designer/{CreatedForm.Id}");

    }



    protected virtual TimeSpan BuildClientTimeout => TimeSpan.FromSeconds(90);

    protected virtual TimeSpan CreatorClientTimeout => TimeSpan.FromSeconds(70);

    protected virtual async Task StartProgressAsync()

    {

        await StopProgressAsync();

        Messenger.ClearAiProgress();

        var subscription = await ChatTurnProgressSubscription.StartAsync(ProgressHub, progress => InvokeAsync(() =>

        {

            if (_disposed) return;

            Messenger.ApplyAssistantProgress(progress);

            StateHasChanged();

        }), Logger);

        if (_disposed)

        {

            await subscription.DisposeAsync();

            throw new OperationCanceledException("Form Creator was closed.");

        }

        _progressSubscription = subscription;

        Messenger.BeginProgressTurn(subscription.TurnId);

    }



    private async Task StopProgressAsync()

    {

        Messenger.EndProgressTurn();

        var subscription = _progressSubscription;

        _progressSubscription = null;

        if (subscription != null) await subscription.DisposeAsync();

    }



    public async ValueTask DisposeAsync()

    {

        _disposed = true;

        await StopProgressAsync();

        ((IDisposable)this).Dispose();

    }



    private void SetBusy(bool value)

    {

        if (value) Messenger.ClearAiProgress();

        Busy = value;

        Messenger.IsSendingMessage = value;

        Messenger.IsWaitingForAiResponse = value;

        if (!_disposed) Messenger.NotifyStateChanged();

    }



    private string DescribeMissing(IReadOnlyList<string>? missing)

    {

        var keys = missing is { Count: > 0 }

            ? missing

            : new[] { FormCreatorKeyFields.Purpose, FormCreatorKeyFields.Fields };

        var names = string.Join(", ", keys.Select(key => key switch

        {

            FormCreatorKeyFields.Purpose => L["Forms.Creator.Missing.Purpose"].Value,

            FormCreatorKeyFields.Fields => L["Forms.Creator.Missing.Fields"].Value,

            _ => key

        }));

        return L["Forms.Creator.MoreDetails", names];

    }



    protected virtual async Task EnsureComposerSessionForTurnAsync()

    {

        if (ComposerSessionId.HasValue) return;

        ComposerSessionId = await Creator.CreateComposerSessionAsync();

        if (ComposerSessionId is Guid sessionId)

            RememberCreatorSession(sessionId);

    }

    protected virtual Guid? ReadStoredCreatorSession()

    {

        if (Navigation == null) return null;

        var query = Navigation.ToAbsoluteUri(Navigation.Uri).Query;

        const string key = "formCreator=";

        var index = query.IndexOf(key, StringComparison.OrdinalIgnoreCase);

        if (index < 0) return null;

        var value = query[(index + key.Length)..];

        var end = value.IndexOf('&');

        if (end >= 0) value = value[..end];

        return Guid.TryParse(Uri.UnescapeDataString(value), out var id) && id != Guid.Empty ? id : null;

    }

    protected virtual void RememberCreatorSession(Guid sessionId)

    {

        if (Navigation == null || sessionId == Guid.Empty) return;

        var next = Navigation.GetUriWithQueryParameter("formCreator", sessionId.ToString("D"));

        if (!string.Equals(next, Navigation.Uri, StringComparison.Ordinal))

            Navigation.NavigateTo(next, replace: true);

    }

    private async Task RestoreComposerTranscriptAsync(Guid sessionId)

    {

        var transcript = await Creator.GetComposerTranscriptAsync(sessionId);

        if (transcript == null) return;

        foreach (var message in transcript.Where(item => !string.IsNullOrWhiteSpace(item.Content)))

            AddMessage(message.Content, message.IsAssistant ? ChatMessageSenderKind.Assistant : ChatMessageSenderKind.Operator);

    }

    private void AddMessage(string content, ChatMessageSenderKind kind) => Messenger.Messages.Add(new ChatMessageDto

    {

        Id = Guid.NewGuid(), Body = content, SenderKind = kind,

        SenderUserId = kind == ChatMessageSenderKind.Operator ? CurrentUser.Id : null,

        CreationTime = DateTime.UtcNow

    });

}

