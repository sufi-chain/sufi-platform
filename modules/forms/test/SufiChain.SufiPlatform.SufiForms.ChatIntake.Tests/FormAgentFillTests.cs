using System.Reflection;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Features;
using SufiChain.SufiPlatform.SufiForms.Fill;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Mcp;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using SufiChain.SufiPlatform.SufiForms.Settings;
using Volo.Abp.Settings;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Guids;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormAgentFillTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task An_invalid_integer_is_rejected_and_not_stored()
    {
        var harness = CreateHarness();
        var session = await harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, null);
        await harness.Coordinator.AnswerAsync(TenantA, session.SessionId, "باشه");
        var filled = await harness.Coordinator.FillFieldAsync(TenantA, session.SessionId, "age", "nope");

        filled.Accepted.ShouldBeFalse();
        filled.ErrorCode.ShouldBe(SufiFormsErrorCodes.FormRecordFieldTypeMismatch);
        var state = await harness.Coordinator.GetFillStateAsync(TenantA, session.SessionId);
        state.Filled.ShouldNotContain("age");
        state.Invalid.ShouldContain("age");
    }

    [Fact]
    public async Task Ask_user_pauses_and_a_valid_answer_resumes_the_fill()
    {
        var harness = CreateHarness();
        var asked = await harness.Coordinator.AskUserAsync(
            TenantA, "intake", Guid.Empty, "سن؟", new[] { "18", "21" }, allowCustomAnswer: false, "age");
        asked.Accepted.ShouldBeTrue();
        asked.Status.ShouldBe(FormFillStatus.AwaitingUserInput);
        asked.Question.ShouldBe("سن؟");

        var rejected = await harness.Coordinator.AnswerAsync(TenantA, asked.SessionId, "nope");
        rejected.Accepted.ShouldBeFalse();
        rejected.Status.ShouldBe(FormFillStatus.AwaitingUserInput);
        rejected.ErrorCode.ShouldBe(SufiFormsErrorCodes.AgentFillAnswerRejected);

        var blocked = await harness.Coordinator.FillFieldAsync(TenantA, asked.SessionId, "age", "18");
        blocked.ErrorCode.ShouldBe(SufiFormsErrorCodes.AgentFillAwaitingUser);
        (await harness.Coordinator.GetFillStateAsync(TenantA, asked.SessionId)).Filled.ShouldNotContain("age");

        var resumed = await harness.Coordinator.AnswerAsync(TenantA, asked.SessionId, "21");
        resumed.Accepted.ShouldBeTrue();
        resumed.Status.ShouldBe(FormFillStatus.Filling);
        (await harness.Coordinator.GetFillStateAsync(TenantA, asked.SessionId)).Filled.ShouldContain("age");
    }

    [Fact]
    public async Task Submit_creates_one_record_and_then_drops_the_session()
    {
        var harness = CreateHarness();
        var session = await harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, "age");
        await harness.Coordinator.AnswerAsync(TenantA, session.SessionId, "30");
        await harness.Coordinator.FillFieldAsync(TenantA, session.SessionId, "note", "سلام");

        var first = await harness.Coordinator.SubmitAsync(TenantA, session.SessionId, "fill-1", approved: true);
        var second = await Should.ThrowAsync<BusinessException>(() =>
            harness.Coordinator.SubmitAsync(TenantA, session.SessionId, "fill-2", approved: true));

        first.CreatedSubmission.ShouldBeTrue();
        first.Status.ShouldBe(FormFillStatus.Submitted);
        second.Code.ShouldBe(SufiFormsErrorCodes.AgentFillSessionNotFound);
        harness.Records.Creates.ShouldBe(1);
        harness.Records.LastInput!.ExternalReference.ShouldBe("fill-1");
        harness.Records.LastInput.SourceModule.ShouldBe(FormAgentFillCoordinator.SourceModule);
        (await harness.Sessions.FindAsync(TenantA, session.SessionId)).ShouldBeNull();
    }

    [Fact]
    public async Task Cancel_removes_the_fill_session()
    {
        var harness = CreateHarness();
        var session = await harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, null);
        var cancelled = await harness.Coordinator.CancelAsync(TenantA, session.SessionId);

        cancelled.Accepted.ShouldBeTrue();
        var missing = await Should.ThrowAsync<BusinessException>(() =>
            harness.Coordinator.GetFillStateAsync(TenantA, session.SessionId));
        missing.Code.ShouldBe(SufiFormsErrorCodes.AgentFillSessionNotFound);
    }

    [Fact]
    public async Task An_existing_external_reference_is_not_created_again()
    {
        var harness = CreateHarness();
        var existingId = Guid.NewGuid();
        harness.Lookup.Existing = new FormRecord(existingId, TenantA, harness.Definition.Id, "intake", 1, "{}")
            .SetExternalReference("fill-1");
        var session = await harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, "age");
        await harness.Coordinator.AnswerAsync(TenantA, session.SessionId, "30");

        var result = await harness.Coordinator.SubmitAsync(TenantA, session.SessionId, "fill-1", approved: true);

        result.CreatedSubmission.ShouldBeFalse();
        result.SubmissionId.ShouldBe(existingId);
        harness.Records.Creates.ShouldBe(0);
    }

    [Fact]
    public async Task A_matching_approval_rule_pauses_submit_until_it_is_approved()
    {
        var harness = CreateHarness();
        harness.Gate.Matches = true;
        var session = await harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, "age");
        await harness.Coordinator.AnswerAsync(TenantA, session.SessionId, "30");
        await harness.Coordinator.FillFieldAsync(TenantA, session.SessionId, "note", "یادداشت");

        var paused = await harness.Coordinator.SubmitAsync(TenantA, session.SessionId, "fill-1", approved: false);
        paused.Status.ShouldBe(FormFillStatus.PausedForApproval);
        paused.Accepted.ShouldBeFalse();
        paused.ErrorCode.ShouldBe(SufiFormsErrorCodes.AgentFillPausedForApproval);
        harness.Records.Creates.ShouldBe(0);
        (await harness.Sessions.FindAsync(TenantA, session.SessionId))!.Status.ShouldBe(FormFillStatus.PausedForApproval);

        var created = await harness.Coordinator.SubmitAsync(TenantA, session.SessionId, "fill-1", approved: true);
        created.CreatedSubmission.ShouldBeTrue();
        created.Status.ShouldBe(FormFillStatus.Submitted);
        harness.Records.Creates.ShouldBe(1);
        (await harness.Sessions.FindAsync(TenantA, session.SessionId)).ShouldBeNull();
    }

    [Fact]
    public async Task Another_tenant_cannot_read_the_fill_session()
    {
        var harness = CreateHarness();
        var session = await harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, null);
        var error = await Should.ThrowAsync<BusinessException>(() =>
            harness.Coordinator.GetFillStateAsync(TenantB, session.SessionId));
        error.Code.ShouldBe(SufiFormsErrorCodes.AgentFillSessionNotFound);
    }

    [Fact]
    public async Task The_branch_path_skips_a_field_the_rule_hides()
    {
        var harness = CreateHarness();
        var session = await harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, "age");
        await harness.Coordinator.AnswerAsync(TenantA, session.SessionId, "30");
        var state = await harness.Coordinator.GetFillStateAsync(TenantA, session.SessionId);
        state.BranchPath.ShouldBe(new[] { "age", "note" });
        state.Missing.ShouldBe(new[] { "note" });
        state.Filled.ShouldBe(new[] { "age" });
    }

    [Fact]
    public void Agent_fill_host_feature_defaults_on()
    {
        SufiFormsFeatures.AgentFill.ShouldBe("SufiForms.AgentFill");
        SufiFormsSettings.AgentFillEnabled.ShouldBe("SufiForms.AgentFillEnabled");
        var context = new Volo.Abp.Features.FeatureDefinitionContext();
        new SufiFormsFeatureDefinitionProvider().Define(context);
        var feature = context.GetGroupOrNull(SufiFormsFeatures.GroupName)!
            .Features.Single(item => item.Name == SufiFormsFeatures.AgentFill);
        feature.DefaultValue.ShouldBe("true");
        SufiFormsSettings.AgentFillEnabled.ShouldBe("SufiForms.AgentFillEnabled");
    }

    [Fact]
    public async Task A_disabled_feature_or_missing_permission_blocks_the_tool()
    {
        var features = new FlagFeatureChecker();
        var permissions = new FlagPermissionChecker();
        var settings = new FlagSettingProvider();
        var access = new FormAgentFillAccess(features, permissions, settings);
        var harness = CreateHarness(access);

        features.Enabled = true;
        var settingOff = await Should.ThrowAsync<BusinessException>(() =>
            harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, null));
        settingOff.Code.ShouldBe(SufiFormsErrorCodes.AgentFillDisabled);

        settings.Enabled = true;
        features.Enabled = false;
        var featureOff = await Should.ThrowAsync<BusinessException>(() =>
            harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, null));
        featureOff.Code.ShouldBe(SufiFormsErrorCodes.AgentFillDisabled);

        features.Enabled = true;
        var denied = await Should.ThrowAsync<AbpAuthorizationException>(() =>
            harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, null));
        denied.Message.ShouldContain(SufiFormsPermissions.Records.Create);

        permissions.Granted = true;
        var asked = await harness.Coordinator.AskUserAsync(TenantA, "intake", Guid.Empty, "سن؟", null, true, null);
        asked.Accepted.ShouldBeTrue();
    }

    [Fact]
    public void Form_tools_declare_read_or_write_effects()
    {
        Effect(nameof(FormAgentFillAppService.GetFillStateAsync)).ShouldBe(AgentActionEffect.Read);
        Effect(nameof(FormAgentFillAppService.AskUserAsync)).ShouldBe(AgentActionEffect.Write);
        Effect(nameof(FormAgentFillAppService.FillFieldAsync)).ShouldBe(AgentActionEffect.Write);
        Effect(nameof(FormAgentFillAppService.SubmitFormAsync)).ShouldBe(AgentActionEffect.Write);
        typeof(FormAgentFillAppService).GetMethod(nameof(FormAgentFillAppService.SubmitApprovedFormAsync))!
            .GetCustomAttribute<SufiAiMcpToolAttribute>().ShouldBeNull();
        typeof(FormAgentFillAppService).GetMethod(nameof(FormAgentFillAppService.CancelAsync))!
            .GetCustomAttribute<SufiAiMcpToolAttribute>().ShouldBeNull();
    }

    private static AgentActionEffect Effect(string methodName)
    {
        var attribute = typeof(FormAgentFillAppService).GetMethod(methodName)!
            .GetCustomAttribute<SufiAiMcpToolAttribute>()!;
        attribute.TryGetEffect(out var effect, out var refusal).ShouldBeTrue(refusal);
        return effect;
    }

    private static Harness CreateHarness(IFormAgentFillAccess? access = null)
    {
        var definition = PublishedForm();
        var records = new RecordingRecords();
        var lookup = new FixedLookup();
        var gate = new FlagGate();
        var sessions = new DistributedFormFillSessionStore(
            new SlidingFormFillSessionCache(),
            Options.Create(new FormFillSessionCacheOptions { IdleTimeout = TimeSpan.FromHours(1) }),
            new FixedFormFillSettings());
        var coordinator = new FormAgentFillCoordinator(
            access ?? new AllowAccess(),
            sessions,
            new FixedDefinitions(definition),
            lookup,
            records,
            new FormRecordValuesValidator(),
            gate,
            SimpleGuidGenerator.Instance);
        return new Harness(coordinator, records, lookup, gate, definition, sessions);
    }

    private static FormDefinition PublishedForm()
    {
        var definition = new FormDefinition(Guid.NewGuid(), TenantA, "intake", "Intake", "پذیرش");
        definition.AddField(new FormField(Guid.NewGuid(), "age", FormFieldType.Integer, "سن", isRequired: true, displayOrder: 1));
        definition.AddField(new FormField(Guid.NewGuid(), "note", FormFieldType.Text, "یادداشت", isRequired: true, displayOrder: 2));
        var hidden = new FormField(Guid.NewGuid(), "extra", FormFieldType.Text, "اضافه", displayOrder: 3);
        hidden.ReplaceBranchRules(
        [
            new FormFieldBranchRule(
                Guid.NewGuid(),
                0,
                FormBranchConditionKind.Always,
                FormBranchAction.Skip,
                targetKey: null)
        ], TenantA);
        definition.AddField(hidden);
        definition.Publish(false);
        return definition;
    }

    private sealed record Harness(
        FormAgentFillCoordinator Coordinator,
        RecordingRecords Records,
        FixedLookup Lookup,
        FlagGate Gate,
        FormDefinition Definition,
        IFormFillSessionStore Sessions);

    private sealed class AllowAccess : IFormAgentFillAccess
    {
        public Task EnsureAsync(string permission) => Task.CompletedTask;
    }

    private sealed class FlagSettingProvider : ISettingProvider
    {
        public bool Enabled { get; set; }

        public Task<string?> GetOrNullAsync(string name) =>
            Task.FromResult<string?>(Enabled ? "true" : "false");

        public Task<List<SettingValue>> GetAllAsync(string[] names) =>
            Task.FromResult(names.Select(name => new SettingValue(name, Enabled ? "true" : "false")).ToList());

        public Task<List<SettingValue>> GetAllAsync() =>
            Task.FromResult(new List<SettingValue>());
    }

    private sealed class FlagFeatureChecker : IFeatureChecker
    {
        public bool Enabled { get; set; }

        public Task<string> GetOrNullAsync(string name) => Task.FromResult(Enabled ? "true" : "false");

        public Task<bool> IsEnabledAsync(string name) => Task.FromResult(Enabled);
    }

    private sealed class FlagPermissionChecker : IPermissionChecker
    {
        public bool Granted { get; set; }

        public Task<bool> IsGrantedAsync(string name) => Task.FromResult(Granted);

        public Task<bool> IsGrantedAsync(System.Security.Claims.ClaimsPrincipal? claimsPrincipal, string name) =>
            Task.FromResult(Granted);

        public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names) =>
            throw new NotSupportedException();

        public Task<MultiplePermissionGrantResult> IsGrantedAsync(System.Security.Claims.ClaimsPrincipal? claimsPrincipal, string[] names) =>
            throw new NotSupportedException();
    }

    private sealed class FixedDefinitions : IFormFillDefinitionReader
    {
        private readonly FormDefinition _definition;

        public FixedDefinitions(FormDefinition definition) => _definition = definition;

        public Task<FormDefinition> GetPublishedAsync(string formKey, CancellationToken cancellationToken = default)
        {
            if (!string.Equals(formKey, _definition.Key, StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessException(SufiFormsErrorCodes.FormDefinitionNotFound);
            }

            return Task.FromResult(_definition);
        }
    }

    private sealed class FixedLookup : IFormFillSubmissionLookup
    {
        public FormRecord? Existing { get; set; }

        public Task<FormRecord?> FindByExternalReferenceAsync(string formKey, string externalReference, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Existing != null &&
                                   string.Equals(Existing.FormKey, formKey, StringComparison.OrdinalIgnoreCase) &&
                                   string.Equals(Existing.ExternalReference, externalReference, StringComparison.Ordinal)
                ? Existing
                : null);
        }
    }

    private sealed class RecordingRecords : IFormRecordAppService
    {
        public int Creates { get; private set; }

        public CreateUpdateFormRecordDto? LastInput { get; private set; }

        public Task<FormRecordDto> CreateAsync(string formKey, CreateUpdateFormRecordDto input)
        {
            Creates++;
            LastInput = input;
            return Task.FromResult(new FormRecordDto
            {
                Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                FormKey = formKey,
                ExternalReference = input.ExternalReference,
                Values = input.Values
            });
        }

        public Task<FormRecordDto> GetAsync(Guid id) => throw new NotSupportedException();

        public Task<SufiChain.SufiPlatform.Application.Dtos.PagedResultDto<FormRecordDto>> QueryAsync(string formKey, FormQueryInput input) =>
            throw new NotSupportedException();

        public Task<FormRecordDto> UpdateAsync(Guid id, CreateUpdateFormRecordDto input) => throw new NotSupportedException();

        public Task DeleteAsync(Guid id) => throw new NotSupportedException();
    }

    private sealed class FlagGate : IFormFillApprovalGate
    {
        public bool Matches { get; set; }

        public Task<bool> PauseSubmitAsync(bool approved, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Matches && !approved);
        }
    }
}
