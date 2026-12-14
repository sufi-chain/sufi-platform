using System.Reflection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

using Shouldly;

using SufiChain.SufiPlatform.SufiForms.Blazor.Components;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.UI.Messages;

using SufiChain.SufiPlatform.SufiForms.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using Xunit;



namespace SufiChain.SufiPlatform.SufiForms;



public class FormCreateWizardNavigationTests

{

    [Theory]

    [InlineData(true, true, true)]

    [InlineData(true, false, true)]

    [InlineData(false, true, true)]

    [InlineData(true, true, false)]

    public async Task Rich_tools_follow_hooshvare_flags_and_platform_capabilities(bool audio, bool attachments, bool platformEnabled)

    {

        var catalog = Substitute.For<IHooshvareCatalogAppService>();

        var workspaceId = Guid.NewGuid();

        catalog.GetByKeyAsync(SufiFormsHooshvareKeys.FormCreator).Returns(new HooshvareCatalogItemDto

        {

            Id = Guid.NewGuid(), WorkspaceId = workspaceId,

            AllowComposerAudio = audio, AllowComposerAttachment = attachments, AllowComposerEmoji = false

        });

        var creator = Substitute.For<IFormCreatorAppService>();

        var sessionId = Guid.NewGuid();

        creator.CreateComposerSessionAsync().Returns(sessionId);

        var capabilities = Substitute.For<IChatComposerCapabilitiesAppService>();

        capabilities.GetAsync(Arg.Any<Guid?>()).Returns(new ChatComposerCapabilitiesDto

        {

            CanUseRichComposer = true, CanRecordVoice = platformEnabled, CanAttachFiles = platformEnabled,

            AllowedFileTypes = SufiChain.SufiPlatform.SufiCom.Chat.ChatAttachmentAllowedFileTypes.All

        });

        var wizard = new TestWizard(creator, catalog, capabilities);



        await wizard.OpenAsync(true);



        wizard.SessionId.ShouldBeNull();

        wizard.Settings!.WorkspaceId.ShouldBe(workspaceId);

        wizard.Capabilities!.CanRecordVoice.ShouldBe(audio && platformEnabled);

        wizard.Capabilities.CanAttachFiles.ShouldBe(attachments && platformEnabled);

        await creator.DidNotReceive().CreateComposerSessionAsync();

        await wizard.InvokeEnsureSessionAsync();

        wizard.SessionId.ShouldBe(sessionId);

        await creator.Received(1).CreateComposerSessionAsync();

    }



    [Fact]

    public async Task Unbound_hooshvare_keeps_manual_creation_and_does_not_open_a_composer_session()

    {

        var catalog = Substitute.For<IHooshvareCatalogAppService>();

        catalog.GetByKeyAsync(SufiFormsHooshvareKeys.FormCreator).Returns(new HooshvareCatalogItemDto

        {

            AllowComposerAudio = true, AllowComposerAttachment = true, WorkspaceId = Guid.Empty

        });

        var creator = Substitute.For<IFormCreatorAppService>();

        var wizard = new TestWizard(creator, catalog);



        await wizard.OpenAsync(true);



        wizard.SessionId.ShouldBeNull();

        wizard.Settings.ShouldBeNull();

        await creator.DidNotReceive().CreateComposerSessionAsync();

    }



    [Theory]

    [InlineData("AIHooshvare:HooshvareNotFound")]

    [InlineData("AIHooshvare:HooshvareDisabled")]

    public async Task Unavailable_hooshvare_finishes_loading_without_blocking_manual_creation(string code)

    {

        var catalog = Substitute.For<IHooshvareCatalogAppService>();

        catalog.GetByKeyAsync(SufiFormsHooshvareKeys.FormCreator)

            .Returns(Task.FromException<HooshvareCatalogItemDto>(new Volo.Abp.BusinessException(code)));

        var wizard = new TestWizard(Substitute.For<IFormCreatorAppService>(), catalog);



        await wizard.OpenAsync(true);



        wizard.Settings.ShouldBeNull();

        wizard.IsLoadingCatalog.ShouldBeFalse();

        wizard.Prompts.ShouldBeEmpty();

    }



    [Fact]

    public async Task Missing_hooshvare_permission_allows_manual_creation()

    {

        var catalog = Substitute.For<IHooshvareCatalogAppService>();

        catalog.GetByKeyAsync(SufiFormsHooshvareKeys.FormCreator)

            .Returns(Task.FromException<HooshvareCatalogItemDto>(new Volo.Abp.Authorization.AbpAuthorizationException()));

        var wizard = new TestWizard(Substitute.For<IFormCreatorAppService>(), catalog);



        await wizard.OpenAsync(true);



        wizard.Settings.ShouldBeNull();

        wizard.IsLoadingCatalog.ShouldBeFalse();

    }



    [Fact]

    public async Task Opening_loads_current_hooshvare_options_and_reopening_resets_model_selection()

    {

        var catalog = Substitute.For<IHooshvareCatalogAppService>();

        var settings = new HooshvareCatalogItemDto

        {

            Id = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), AllowUserModelSelection = true,

            AllowComposerEmoji = true, ShortcutPromptsJson = "[\"Registration form\"]"

        };

        catalog.GetByKeyAsync(SufiFormsHooshvareKeys.FormCreator).Returns(settings);

        var wizard = new TestWizard(Substitute.For<IFormCreatorAppService>(), catalog);

        await wizard.OpenAsync(true);

        wizard.Settings.ShouldBeSameAs(settings);

        wizard.Prompts.ShouldContain("Registration form");

        wizard.EmojiAvailable.ShouldBeTrue();

        var model = Guid.NewGuid();

        wizard.SelectModel(model);

        wizard.SelectedModel.ShouldBe(model);

        wizard.SetBusy(true);

        wizard.SelectModel(Guid.NewGuid());

        wizard.SelectedModel.ShouldBe(model);

        wizard.SetBusy(false);

        await wizard.OpenAsync(false);

        settings.AllowUserModelSelection = false;

        await wizard.OpenAsync(true);

        wizard.SelectedModel.ShouldBeNull();

        wizard.Settings!.AllowUserModelSelection.ShouldBeFalse();

        await catalog.Received(2).GetByKeyAsync(SufiFormsHooshvareKeys.FormCreator);

    }



    [Fact]

    public async Task Next_opens_existing_proposal_without_another_provider_request()

    {

        var service = Substitute.For<IFormCreatorAppService>();

        var wizard = new TestWizard(service);

        await wizard.NextAsync();

        wizard.CurrentStep.ShouldBe(1);

        wizard.Document.ShouldBe("The approved conversation proposal");

        await service.DidNotReceiveWithAnyArgs().ConverseAsync(default!);

        await service.DidNotReceiveWithAnyArgs().BuildAsync(default!);

    }



    [Fact]

    public async Task Step_headers_cannot_bypass_confirmation_or_leave_an_active_request()

    {

        var wizard = new TestWizard(Substitute.For<IFormCreatorAppService>());

        await wizard.HeaderAsync(2);

        wizard.CurrentStep.ShouldBe(0);

        await wizard.NextAsync();

        wizard.SetBusy(true);

        await wizard.HeaderAsync(0);

        wizard.CurrentStep.ShouldBe(1);

        wizard.SetBusy(false);

        await wizard.HeaderAsync(0);

        wizard.CurrentStep.ShouldBe(0);

    }



    [Fact]
    public async Task Building_state_clears_when_the_build_does_not_return()
    {
        var service = Substitute.For<IFormCreatorAppService>();
        service.BuildAsync(Arg.Any<FormCreatorBuildInput>())
            .Returns(new TaskCompletionSource<FormDefinitionDto>().Task);
        var wizard = new TimeoutWizard(service);

        await wizard.InvokeBuildAsync();

        wizard.CurrentStep.ShouldBe(1);
        wizard.IsBusy.ShouldBeFalse();
        await wizard.Errors.Received(1).ErrorAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Review_builds_the_proposal_without_sending_a_user_turn()
    {
        var service = Substitute.For<IFormCreatorAppService>();
        service.ConverseAsync(Arg.Any<FormCreatorConversationInput>()).Returns(new FormCreatorReplyDto
        {
            Message = "Ready",
            Proposal = "# Contact\n- Name"
        });
        var wizard = new ReviewWizard(service);
        wizard.AddUser("a short contact form with three fields: name, email, message");

        await wizard.NextAsync();

        wizard.CurrentStep.ShouldBe(1);
        wizard.Document.ShouldBe("# Contact\n- Name");
        wizard.OperatorCount.ShouldBe(1);
        await service.Received(1).ConverseAsync(Arg.Is<FormCreatorConversationInput>(input =>
            input.PrepareProposal
            && input.Message == string.Empty
            && input.History.Count == 1
            && !input.History[0].IsAssistant
            && input.History[0].Content.Contains("name, email, message")));
        await service.DidNotReceiveWithAnyArgs().BuildAsync(default!);
    }

    [Fact]
    public async Task Review_names_the_missing_key_fields_and_stays_off_confirm()
    {
        var service = Substitute.For<IFormCreatorAppService>();
        service.ConverseAsync(Arg.Any<FormCreatorConversationInput>()).Returns(new FormCreatorReplyDto
        {
            Missing = new List<string> { FormCreatorKeyFields.Purpose, FormCreatorKeyFields.Fields }
        });
        var wizard = new ReviewWizard(service);
        wizard.AddUser("hello");

        await wizard.NextAsync();

        wizard.CurrentStep.ShouldBe(0);
        wizard.OperatorCount.ShouldBe(1);
        await wizard.Errors.Received(1).WarnAsync(Arg.Is<string>(text =>
            text.Contains("Forms.Creator.Missing.Purpose") && text.Contains("Forms.Creator.Missing.Fields")));
        await service.Received(1).ConverseAsync(Arg.Any<FormCreatorConversationInput>());
    }

    private sealed class ReviewWizard : TestWizard
    {
        public IUiMessageService Errors { get; } = Substitute.For<IUiMessageService>();

        public ReviewWizard(IFormCreatorAppService service) : base(service)
        {
            Proposal = string.Empty;
            ProposalReady = false;
            SetPrivate("_messageService", Errors);
            SetPrivate("_logger", NullLogger<FormCreateWizard>.Instance);
            SetPrivate("_localizer", FormattingLocalizer.Instance);
        }

        public void AddUser(string body) => Messenger.Messages.Add(new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            Body = body,
            SenderKind = ChatMessageSenderKind.Operator,
            CreationTime = DateTime.UtcNow
        });

        public int OperatorCount => Messenger.Messages.Count(message => message.SenderKind == ChatMessageSenderKind.Operator);

        protected override Task StartProgressAsync() => Task.CompletedTask;

        private void SetPrivate(string name, object value)
        {
            for (var type = GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null)
                {
                    continue;
                }

                field.SetValue(this, value);
                return;
            }
        }
    }

    private sealed class FormattingLocalizer : IStringLocalizer
    {
        public static readonly FormattingLocalizer Instance = new();

        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, name + ":" + string.Join("|", arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    [Fact]
    public async Task Build_timeout_returns_to_confirm_and_offers_retry()
    {
        var service = Substitute.For<IFormCreatorAppService>();
        service.BuildAsync(Arg.Any<FormCreatorBuildInput>())
            .Returns<Task<FormDefinitionDto>>(_ => throw new TimeoutException());
        var wizard = new BuildFailureWizard(service);

        await wizard.InvokeBuildAsync();

        wizard.CurrentStep.ShouldBe(1);
        wizard.Failed.ShouldBeTrue();
        wizard.Error.ShouldNotBeNull();
        wizard.Error.ShouldContain("SufiForms:CreatorResponseTimedOut");
        await wizard.Errors.Received(1).ErrorAsync(Arg.Is<string>(text => text.Contains("SufiForms:CreatorResponseTimedOut")));
    }

    private sealed class BuildFailureWizard : TestWizard
    {
        public IUiMessageService Errors { get; } = Substitute.For<IUiMessageService>();

        public BuildFailureWizard(IFormCreatorAppService service) : base(service)
        {
            SetPrivate("_messageService", Errors);
            SetPrivate("_logger", NullLogger<FormCreateWizard>.Instance);
            SetPrivate("_localizer", FormattingLocalizer.Instance);
        }

        public bool Failed => BuildFailed;

        public string? Error => BuildError;

        public Task InvokeBuildAsync() => base.BuildAsync();

        protected override Task StartProgressAsync() => Task.CompletedTask;

        private void SetPrivate(string name, object value)
        {
            for (var type = GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null)
                {
                    continue;
                }

                field.SetValue(this, value);
                return;
            }
        }
    }

    private sealed class TimeoutWizard : TestWizard
    {
        public IUiMessageService Errors { get; } = Substitute.For<IUiMessageService>();

        public TimeoutWizard(IFormCreatorAppService service) : base(service)
        {
            SetPrivate("_messageService", Errors);
            SetPrivate("_logger", NullLogger<FormCreateWizard>.Instance);
            SetPrivate("_localizer", PassThroughLocalizer.Instance);
        }

        private void SetPrivate(string name, object value)
        {
            for (var type = GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null) continue;
                field.SetValue(this, value);
                return;
            }
        }

        public bool IsBusy => Busy;

        public Task InvokeBuildAsync() => base.BuildAsync();

        protected override TimeSpan BuildClientTimeout => TimeSpan.FromMilliseconds(40);

        protected override Task StartProgressAsync() => Task.CompletedTask;
    }

    private sealed class PassThroughLocalizer : IStringLocalizer
    {
        public static readonly PassThroughLocalizer Instance = new();
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private class TestWizard : FormCreateWizard

    {

        public TestWizard(IFormCreatorAppService service, IHooshvareCatalogAppService? catalog = null,

            IChatComposerCapabilitiesAppService? capabilities = null)

        {

            Creator = service;

            HooshvareCatalog = catalog!;

            ComposerCapabilities = capabilities!;

            Proposal = "The approved conversation proposal";

            ProposalReady = true;

        }

        public int CurrentStep => Step;

        public Guid? SessionId => ComposerSessionId;

        public Task InvokeEnsureSessionAsync() => EnsureComposerSessionForTurnAsync();

        public ChatComposerCapabilitiesDto? Capabilities => Messenger.ComposerCapabilities;

        public string Document => Proposal;

        public Task NextAsync() => ReviewAsync();

        public Task HeaderAsync(int step) => OnStepChangedAsync(step);

        public void SetBusy(bool busy) => Busy = busy;

        public HooshvareCatalogItemDto? Settings => Hooshvare;

        public bool IsLoadingCatalog => LoadingCatalog;

        public IReadOnlyList<string> Prompts => ShortcutPrompts;

        public Guid? SelectedModel => ModelConfigurationId;

        public bool EmojiAvailable => Messenger.ComposerCapabilities?.CanUseRichComposer == true;

        public void SelectModel(Guid? id) => OnModelChanged(id);

        public Task OpenAsync(bool open) { Open = open; return OnParametersSetAsync(); }

    }

}

