using System.Reflection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

public class AgentFoundationsTests
{
    private static readonly DateTime Now = new(2026, 10, 29, 12, 0, 0, DateTimeKind.Utc);

    private static readonly IGuidGenerator Guids = SimpleGuidGenerator.Instance;

    [Fact]
    public void Every_known_tool_has_an_effect_and_descriptions_are_untrusted()
    {
        McpToolClassification.KnownTools.Count.ShouldBe(McpToolClassification.KnownToolCount);
        McpToolClassification.KnownToolCount.ShouldBe(102);
        McpToolClassification.KnownTools.Select(tool => tool.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count().ShouldBe(102);
        McpToolClassification.DescriptionsAreTrusted.ShouldBeFalse();
        McpToolClassification.PublishClassToolNames.ShouldBe(new[] { "cms.publish_page" });

        McpToolClassification.KnownTools.Count(tool => tool.Name.StartsWith("cms.", StringComparison.Ordinal)).ShouldBe(29);
        McpToolClassification.KnownTools.Count(tool => tool.Name.StartsWith("forms.", StringComparison.Ordinal)).ShouldBe(14);
        McpToolClassification.KnownTools.Count(tool => tool.Name.StartsWith("finance.", StringComparison.Ordinal)).ShouldBe(8);
        McpToolClassification.KnownTools.Count(tool => tool.Name.StartsWith("identity.", StringComparison.Ordinal)).ShouldBe(6);

        foreach (var known in McpToolClassification.KnownTools)
        {
            var described = McpToolClassification.Describe(known.Name, known.ReadOnly);
            described.DescriptionIsTrusted.ShouldBeFalse();
            if (McpToolClassification.IsPublishClass(known.Name))
            {
                described.IsPublishClass.ShouldBeTrue();
                described.Effect.ShouldBe(McpToolEffect.Write);
                described.Category.ShouldBe(AgentToolApprovalCategories.Publish);
                continue;
            }

            described.IsPublishClass.ShouldBeFalse();
            described.Effect.ShouldBe(known.Name.StartsWith("cms.", StringComparison.Ordinal) && !known.ReadOnly
                ? McpToolEffect.Draft
                : known.ReadOnly ? McpToolEffect.Read : McpToolEffect.Write);
        }
    }

    [Fact]
    public void Read_only_and_limited_callers_cannot_see_or_run_tools_above_their_level()
    {
        var tools = McpToolClassification.KnownTools.Select(known => McpToolClassification.Describe(known.Name, known.ReadOnly)).ToList();
        AgentToolGate.Visible(AgentAccessLevel.ReadOnly, tools).ShouldAllBe(tool => tool.Effect == McpToolEffect.Read);
        AgentToolGate.Visible(AgentAccessLevel.Limited, tools).ShouldAllBe(tool => tool.Effect == McpToolEffect.Read || tool.Effect == McpToolEffect.Draft);
        AgentToolGate.Visible(AgentAccessLevel.Limited, tools).ShouldContain(tool => tool.Name == "cms.save_page_draft");
        AgentToolGate.Visible(AgentAccessLevel.Limited, tools).ShouldNotContain(tool => tool.Name == "forms.create_record");
        AgentToolGate.Visible(AgentAccessLevel.Limited, tools).ShouldNotContain(tool => tool.Name == "cms.publish_page");

        var executed = false;
        var rejected = AgentToolGate.Evaluate(
            AgentAccessLevel.ReadOnly,
            Tool("forms.create_record"),
            AgentToolApprovalList.WithHostMinimum(),
            Empty(),
            Empty(),
            maxDistinctToolCalls: null);
        rejected.Kind.ShouldBe(AgentToolDecisionKind.Rejected);
        AgentToolGate.TryExecute(rejected, () => executed = true).ShouldBeFalse();
        executed.ShouldBeFalse();

        var draft = AgentToolGate.Evaluate(
            AgentAccessLevel.Limited,
            Tool("cms.save_page_draft"),
            AgentToolApprovalList.WithHostMinimum(),
            Empty(),
            Empty(),
            null);
        draft.Kind.ShouldBe(AgentToolDecisionKind.Allowed);
        AgentToolGate.TryExecute(draft, () => true).ShouldBeTrue();

        AgentToolGate.Evaluate(
            AgentAccessLevel.Limited,
            Tool("forms.create_record"),
            AgentToolApprovalList.WithHostMinimum(),
            Empty(),
            Empty(),
            null).Kind.ShouldBe(AgentToolDecisionKind.Rejected);
    }

    [Fact]
    public void Limited_agent_cannot_publish()
    {
        var publish = Tool("cms.publish_page");
        publish.Effect.ShouldBe(McpToolEffect.Write);
        var decision = AgentToolGate.Evaluate(
            AgentAccessLevel.Limited,
            publish,
            AgentToolApprovalList.WithHostMinimum(),
            Empty(),
            Empty(),
            null);
        decision.Kind.ShouldBe(AgentToolDecisionKind.Rejected);
        AgentToolGate.TryExecute(decision, () => true).ShouldBeFalse();
    }

    [Fact]
    public void Full_access_runs_an_unlisted_write_and_stops_for_host_approval_rules()
    {
        var rules = AgentToolApprovalList.WithHostMinimum();
        var executed = false;
        var write = AgentToolGate.Evaluate(
            AgentAccessLevel.Full,
            Tool("forms.create_record"),
            rules,
            Empty(),
            Empty(),
            null);
        write.Kind.ShouldBe(AgentToolDecisionKind.Allowed);
        AgentToolGate.TryExecute(write, () => executed = true).ShouldBeTrue();
        executed.ShouldBeTrue();

        AssertPaused(Tool("contacts.send_onboarding_otp"), rules);
        AssertPaused(Tool("calendar.create_event"), rules);
        AssertPaused(Synthetic("payments.refund", AgentToolApprovalCategories.Payment), rules);
        AssertPaused(Synthetic("helpdesk.ticket.close", AgentToolApprovalCategories.HelpDeskAgent), rules);
        AssertPaused(Synthetic("cms.publish_page", AgentToolApprovalCategories.Publish), rules);
        AssertPaused(Tool("cms.publish_page"), rules);

        AgentToolGate.Evaluate(
            AgentAccessLevel.Full,
            Tool("calendar.search_events"),
            rules,
            Empty(),
            Empty(),
            null).Kind.ShouldBe(AgentToolDecisionKind.Allowed);
    }

    [Fact]
    public void Approval_pauses_until_a_reviewer_decides_and_rejection_never_executes()
    {
        var rules = AgentToolApprovalList.WithHostMinimum();
        var tool = Tool("contacts.send_onboarding_otp");
        var paused = AgentToolGate.Evaluate(AgentAccessLevel.Full, tool, rules, Empty(), Empty(), null);
        paused.Kind.ShouldBe(AgentToolDecisionKind.PausedForApproval);
        var ran = false;
        AgentToolGate.TryExecute(paused, () => ran = true).ShouldBeFalse();
        ran.ShouldBeFalse();

        var approved = AgentToolGate.Evaluate(AgentAccessLevel.Full, tool, rules, Empty(), Empty(), null, approved: true);
        AgentToolGate.TryExecute(approved, () => ran = true).ShouldBeTrue();
        ran.ShouldBeTrue();

        var rejectedRun = Run(1);
        var calls = 0;
        rejectedRun.SuspendForApproval(tool.Name, "send-1", Now, Guids);
        rejectedRun.Status.ShouldBe(AgentRunStatus.Suspended);
        rejectedRun.TryApplyApprovedSideEffect(Guid.NewGuid(), () =>
        {
            calls++;
            return "sent";
        }).ShouldBeNull();
        rejectedRun.RejectPending(Now, Guids);
        rejectedRun.Status.ShouldBe(AgentRunStatus.Failed);
        rejectedRun.TryApplyApprovedSideEffect(Guid.NewGuid(), () =>
        {
            calls++;
            return "sent";
        }).ShouldBeNull();
        calls.ShouldBe(0);
    }

    [Fact]
    public void Tenant_approval_additions_apply_on_the_next_call_and_host_rules_stay()
    {
        var rules = AgentToolApprovalList.WithHostMinimum();
        var hostRule = rules.Rules.Single(rule => rule.Category == AgentToolApprovalCategories.Publish);
        var error = Should.Throw<BusinessException>(() => rules.Remove(hostRule.Id));
        error.Code.ShouldBe(AIHooshvareErrorCodes.HostApprovalRuleCannotBeRemoved);
        rules.Rules.ShouldContain(rule => rule.Id == hostRule.Id);

        var tenantId = Guid.NewGuid();
        var added = rules.AddTenantRule(
            Guid.NewGuid(),
            tenantId,
            AgentToolApprovalMatchKind.ToolName,
            effect: null,
            toolName: "forms.create_record",
            category: null);
        AgentToolGate.Evaluate(AgentAccessLevel.Full, Tool("forms.create_record"), rules, Empty(), Empty(), null)
            .Kind.ShouldBe(AgentToolDecisionKind.PausedForApproval);

        rules.Remove(added.Id);
        AgentToolGate.Evaluate(AgentAccessLevel.Full, Tool("forms.create_record"), rules, Empty(), Empty(), null)
            .Kind.ShouldBe(AgentToolDecisionKind.Allowed);
    }

    [Fact]
    public void Missing_permission_is_denied_and_the_tool_budget_returns_a_message()
    {
        var rules = AgentToolApprovalList.WithHostMinimum();
        var required = McpToolClassification.Describe("identity.get_user", readOnly: true, requiresPermission: true, permissionName: "Identity.Users");
        AgentToolGate.Evaluate(AgentAccessLevel.ReadOnly, required, rules, Empty(), Empty(), null)
            .Kind.ShouldBe(AgentToolDecisionKind.PermissionDenied);

        var unnamed = McpToolClassification.Describe("identity.get_user", true, requiresPermission: true, permissionName: " ");
        AgentToolGate.Evaluate(AgentAccessLevel.ReadOnly, unnamed, rules, Empty(), Empty(), null)
            .Kind.ShouldBe(AgentToolDecisionKind.PermissionDenied);

        var allowed = AgentToolGate.Evaluate(
            AgentAccessLevel.ReadOnly,
            required,
            rules,
            new HashSet<string>(StringComparer.Ordinal) { "Identity.Users" },
            Empty(),
            null);
        allowed.Kind.ShouldBe(AgentToolDecisionKind.Allowed);

        var distinct = new HashSet<string>(StringComparer.Ordinal) { "identity.get_user" };
        AgentToolDecision? budget = null;
        Should.NotThrow(() => budget = AgentToolGate.Evaluate(
            AgentAccessLevel.ReadOnly,
            Tool("identity.list_roles"),
            rules,
            new HashSet<string>(StringComparer.Ordinal) { "Identity.Users" },
            distinct,
            maxDistinctToolCalls: 1));
        budget.ShouldNotBeNull();
        budget.Kind.ShouldBe(AgentToolDecisionKind.BudgetExceeded);
        budget.Message.ShouldBe(AgentToolGovernanceMessages.BudgetExceeded);
        AgentToolGate.TryExecute(budget, () => true).ShouldBeFalse();

        AgentToolGate.Evaluate(AgentAccessLevel.ReadOnly, Tool("identity.get_user"), rules, new HashSet<string> { "Identity.Users" }, distinct, 1)
            .Kind.ShouldBe(AgentToolDecisionKind.Allowed);
    }

    [Fact]
    public void Assistant_kind_is_forced_to_read_only()
    {
        AgentToolGate.AccessFor(HooshvareKind.Assistant, AgentAccessLevel.Full).ShouldBe(AgentAccessLevel.ReadOnly);
        AgentToolGate.AccessFor(HooshvareKind.Copilot, AgentAccessLevel.Full).ShouldBe(AgentAccessLevel.Full);
        AgentToolGate.AccessFor(HooshvareKind.Agent, AgentAccessLevel.Limited).ShouldBe(AgentAccessLevel.Limited);
    }

    [Fact]
    public void Resume_skips_finished_steps_and_a_side_effect_runs_once()
    {
        var run = Run(4, stepKinds:
        [
            AgentRunStepKind.LlmCall,
            AgentRunStepKind.ToolCall,
            AgentRunStepKind.LlmCall,
            AgentRunStepKind.ToolCall
        ]);
        var token = run.AcquireLease("worker");
        run.CompleteStep(1, "one", "worker", token, Now, Guids).ShouldBeTrue();
        run.CompleteStep(2, "two", "worker", token, Now, Guids).ShouldBeTrue();

        var ran = run.ResumePending("worker", token, Now, Guids, step => "step-" + step.Sequence);
        ran.ShouldBe(new[] { 3, 4 });
        run.Status.ShouldBe(AgentRunStatus.Completed);
        run.Outcome.ShouldBe("one\ntwo\nstep-3\nstep-4");
        run.AuditTrail.Count(entry => entry.Action == "Checkpoint").ShouldBe(4);

        var calls = 0;
        var effectId = Guid.NewGuid();
        run.ApplySideEffect(effectId, "invoice-1", () =>
        {
            calls++;
            return "created";
        }).ShouldBe("created");
        run.ApplySideEffect(Guid.NewGuid(), "invoice-1", () =>
        {
            calls++;
            return "created-again";
        }).ShouldBe("created");
        calls.ShouldBe(1);
    }

    [Fact]
    public void Only_the_lease_holder_advances_the_run()
    {
        var run = Run(2);
        var first = run.AcquireLease("worker-a");
        var second = run.AcquireLease("worker-b");
        second.ShouldBeGreaterThan(first);
        run.CompleteStep(1, "late", "worker-a", first, Now, Guids).ShouldBeFalse();
        run.Steps.Single(step => step.Sequence == 1).Status.ShouldBe(AgentRunStepStatus.Pending);
        run.CompleteStep(1, "held", "worker-b", second, Now, Guids).ShouldBeTrue();
        run.Steps.Single(step => step.Sequence == 1).Result.ShouldBe("held");
        run.ResumePending("worker-a", first, Now, Guids, _ => "no").ShouldBeEmpty();
    }

    [Fact]
    public void A_failed_step_keeps_the_partial_result_and_retries_then_dead_letter()
    {
        var run = Run(3, maxRetries: 1);
        var token = run.AcquireLease("worker");
        run.CompleteStep(1, "kept", "worker", token, Now, Guids).ShouldBeTrue();
        run.FailStep(2, "boom", "worker", token, Now, Guids).ShouldBeTrue();
        run.Status.ShouldBe(AgentRunStatus.Failed);
        run.PartialResult.ShouldBe("kept");
        run.Id.ShouldNotBe(Guid.Empty);
        run.Steps.Count.ShouldBe(3);

        run.FailStep(2, "boom-again", "worker", token, Now, Guids).ShouldBeTrue();
        run.Status.ShouldBe(AgentRunStatus.DeadLetter);
        run.Steps.Single(step => step.Sequence == 2).FailureCount.ShouldBe(2);
        run.PartialResult.ShouldBe("kept");
        run.ApplyCommand(AgentRunCommand.Resume, "worker", token).ShouldBe(AgentRunStatus.DeadLetter);
        run.Steps.Single(step => step.Sequence == 2).Status.ShouldBe(AgentRunStepStatus.Failed);
    }

    [Fact]
    public void Suspended_or_failed_run_refuses_to_complete_a_step()
    {
        var suspended = Run(2);
        var token = suspended.AcquireLease("worker");
        suspended.SuspendForApproval("contacts.send_onboarding_otp", "send-1", Now, Guids);
        suspended.CompleteStep(1, "bypass", "worker", token, Now, Guids).ShouldBeFalse();
        suspended.ResumePending("worker", token, Now, Guids, _ => "bypass").ShouldBeEmpty();
        suspended.Status.ShouldBe(AgentRunStatus.Suspended);
        suspended.Steps.ShouldAllBe(step => step.Status == AgentRunStepStatus.Pending);
        suspended.ApprovePending(Now, Guids);
        suspended.Status.ShouldBe(AgentRunStatus.Running);

        var failed = Run(1);
        var failedToken = failed.AcquireLease("worker");
        failed.FailStep(1, "boom", "worker", failedToken, Now, Guids).ShouldBeTrue();
        failed.CompleteStep(1, "bypass", "worker", failedToken, Now, Guids).ShouldBeFalse();
        failed.ResumePending("worker", failedToken, Now, Guids, _ => "bypass").ShouldBeEmpty();
        failed.Status.ShouldBe(AgentRunStatus.Failed);
        failed.Steps.Single().Status.ShouldBe(AgentRunStepStatus.Failed);
    }

    [Fact]
    public void Resume_retries_a_failed_step_and_a_second_failure_dead_letters()
    {
        var run = Run(2, maxRetries: 1);
        var token = run.AcquireLease("worker");
        run.CompleteStep(1, "kept", "worker", token, Now, Guids).ShouldBeTrue();
        run.FailStep(2, "boom", "worker", token, Now, Guids).ShouldBeTrue();
        run.ApplyCommand(AgentRunCommand.Resume, "other", token).ShouldBe(AgentRunStatus.Failed);
        run.ApplyCommand(AgentRunCommand.Resume, "worker", token).ShouldBe(AgentRunStatus.Running);
        run.PendingSequences().ShouldBe(new[] { 2 });
        var retried = run.Steps.Single(item => item.Sequence == 2);
        retried.Status.ShouldBe(AgentRunStepStatus.Pending);
        retried.FailureCount.ShouldBe(1);

        var ran = run.ResumePending("worker", token, Now, Guids, item => "retried-" + item.Sequence);
        ran.ShouldBe(new[] { 2 });
        run.Status.ShouldBe(AgentRunStatus.Completed);
        run.Outcome.ShouldBe("kept\nretried-2");

        var exhausted = Run(1, maxRetries: 1);
        var exhaustedToken = exhausted.AcquireLease("worker");
        exhausted.FailStep(1, "boom", "worker", exhaustedToken, Now, Guids).ShouldBeTrue();
        exhausted.ApplyCommand(AgentRunCommand.Resume, "worker", exhaustedToken).ShouldBe(AgentRunStatus.Running);
        exhausted.FailStep(1, "boom-again", "worker", exhaustedToken, Now, Guids).ShouldBeTrue();
        exhausted.Status.ShouldBe(AgentRunStatus.DeadLetter);
        exhausted.ApplyCommand(AgentRunCommand.Resume, "worker", exhaustedToken).ShouldBe(AgentRunStatus.DeadLetter);
        exhausted.ResumePending("worker", exhaustedToken, Now, Guids, _ => "no").ShouldBeEmpty();
        exhausted.Steps.Single().Status.ShouldBe(AgentRunStepStatus.Failed);
        exhausted.Steps.Single().FailureCount.ShouldBe(2);
    }

    [Fact]
    public void Duplicate_start_resume_and_cancel_converge()
    {
        var run = Run(1);
        var token = run.AcquireLease("worker");
        run.ApplyCommand(AgentRunCommand.Start, "worker", token).ShouldBe(AgentRunStatus.Running);
        run.ApplyCommand(AgentRunCommand.Start, "worker", token).ShouldBe(AgentRunStatus.Running);
        run.ApplyCommand(AgentRunCommand.Cancel, "worker", token).ShouldBe(AgentRunStatus.Cancelled);
        run.ApplyCommand(AgentRunCommand.Cancel, "worker", token).ShouldBe(AgentRunStatus.Cancelled);
        run.ApplyCommand(AgentRunCommand.Start, "worker", token).ShouldBe(AgentRunStatus.Cancelled);
        run.ApplyCommand(AgentRunCommand.Resume, "worker", token).ShouldBe(AgentRunStatus.Cancelled);

        var finished = Run(1);
        var finishedToken = finished.AcquireLease("worker");
        finished.CompleteStep(1, "done", "worker", finishedToken, Now, Guids).ShouldBeTrue();
        finished.ApplyCommand(AgentRunCommand.Resume, "worker", finishedToken).ShouldBe(AgentRunStatus.Completed);
        finished.ApplyCommand(AgentRunCommand.Start, "other", 99).ShouldBe(AgentRunStatus.Completed);

        var eto = finished.ToCompletedEto(Now);
        eto.RunId.ShouldBe(finished.Id);
        eto.RoutedAgentKey.ShouldBe(ProductAgentKeys.Cms);
        eto.Outcome.ShouldBe("done");
        eto.Source.ShouldBe("SufiAI.Hooshvare");
        var eventName = typeof(AgentRunCompletedEto).GetCustomAttributes(inherit: false)
            .Single(attribute => attribute.GetType().Name == "EventNameAttribute");
        var eventNameValue = eventName.GetType().GetProperty("EventName")?.GetValue(eventName)
            ?? eventName.GetType().GetProperty("Name")?.GetValue(eventName);
        eventNameValue.ShouldBe("SufiAI.Hooshvare.AgentRunCompleted");
        Should.Throw<BusinessException>(() => Run(1).ToCompletedEto(Now))
            .Code.ShouldBe(AIHooshvareErrorCodes.AgentRunNotCompleted);
    }

    [Fact]
    public void Catalog_filters_by_skill_permission_and_feature_and_picks_up_later_hooshvares()
    {
        SufiAiHooshvaresFeatures.AgentsDefaultValue.ShouldBe("false");
        var feature = SufiAiHooshvaresFeatures.Agents;
        ProductAgentDirectory.Query(new AgentCatalogRequest()).Agents.ShouldBeEmpty();

        var enabled = new HashSet<string>(StringComparer.Ordinal) { feature };
        var bySkill = ProductAgentDirectory.Query(new AgentCatalogRequest
        {
            SkillOrTag = "payments",
            EnabledFeatures = enabled
        });
        bySkill.Agents.Select(agent => agent.Key).ShouldBe(new[] { ProductAgentKeys.Finance });

        var createdLater = new AgentCatalogHooshvare
        {
            Key = "SufiCMS:Later",
            SourceModule = "SufiCMS",
            Kind = HooshvareKind.Copilot
        };
        var restricted = new AgentCatalogHooshvare
        {
            Key = "SufiCMS:Restricted",
            SourceModule = "SufiCMS",
            Kind = HooshvareKind.Copilot,
            RequiredPermissionName = "CMS.Edit"
        };
        var otherTenant = new AgentCatalogHooshvare
        {
            Key = "SufiCMS:OtherTenant",
            SourceModule = "SufiCMS",
            Kind = HooshvareKind.Copilot
        };
        var withoutPermission = ProductAgentDirectory.Query(new AgentCatalogRequest
        {
            EnabledFeatures = enabled,
            Hooshvares = new[] { createdLater, restricted, otherTenant }
        });
        var cms = withoutPermission.HooshvaresByAgent[ProductAgentKeys.Cms];
        cms.Select(item => item.Key).ShouldBe(new[] { "SufiCMS:Later", "SufiCMS:OtherTenant" }, ignoreOrder: true);

        var withPermission = ProductAgentDirectory.Query(new AgentCatalogRequest
        {
            EnabledFeatures = enabled,
            Permissions = new HashSet<string>(StringComparer.Ordinal) { "CMS.Edit" },
            Hooshvares = new[] { restricted }
        });
        withPermission.HooshvaresByAgent[ProductAgentKeys.Cms].Single().Key.ShouldBe("SufiCMS:Restricted");

        var attached = new AgentHooshvareAddition(Guid.NewGuid(), Guid.NewGuid(), ProductAgentKeys.Ops, "custom.later");
        var custom = new AgentCatalogHooshvare
        {
            Key = "custom.later",
            SourceModule = "Custom.Later",
            Kind = HooshvareKind.Assistant
        };
        var added = ProductAgentDirectory.Query(new AgentCatalogRequest
        {
            EnabledFeatures = enabled,
            Hooshvares = new[] { custom },
            Additions = new[] { attached }
        });
        added.HooshvaresByAgent[ProductAgentKeys.Ops].Single().Key.ShouldBe("custom.later");
        added.HooshvaresByAgent[ProductAgentKeys.Cms].ShouldBeEmpty();
    }

    [Fact]
    public void Handoff_guards_refuse_cycles_depth_budget_and_a_disabled_or_failed_target()
    {
        Accept(ProductAgentKeys.Chat, ProductAgentKeys.HelpDesk, ["chat"], 0);
        Accept(ProductAgentKeys.HelpDesk, ProductAgentKeys.Finance, ["chat", "helpdesk"], 1);
        Refuse(ProductAgentKeys.Finance, ProductAgentKeys.Ops, ["chat", "helpdesk", "finance"], 2, "depth");
        Refuse(ProductAgentKeys.HelpDesk, ProductAgentKeys.Chat, ["chat", "helpdesk"], 1, "cycles");

        Accept(ProductAgentKeys.Chat, ProductAgentKeys.Cms, ["chat"], 3);
        Refuse(ProductAgentKeys.Chat, ProductAgentKeys.Cms, ["chat"], AgentHandoffLimits.MaxDelegationsPerTurn, "budget");

        Refuse(ProductAgentKeys.Chat, ProductAgentKeys.Cms, ["chat"], 0, "disabled", disabled: [ProductAgentKeys.Cms]);
        Refuse(ProductAgentKeys.Chat, ProductAgentKeys.Cms, ["chat"], 0, "failed", failed: [ProductAgentKeys.Cms]);
        Refuse(ProductAgentKeys.Ops, ProductAgentKeys.Cms, ["ops"], 0, "edge");
    }

    [Fact]
    public void HelpDesk_board_hooshvare_is_owned_by_ticketing()
    {
        var board = PlatformHooshvareOwnership.Seeded.Single(item =>
            item.Key == PlatformHooshvareKeys.HelpDeskBoard);
        board.Key.ShouldBe("SufiHelpDesk:Board");
        board.SourceModule.ShouldBe("HelpDesk.Ticketing");
        board.Kind.ShouldBe(HooshvareKind.Assistant);
    }

    [Fact]
    public void Every_platform_hooshvare_key_is_owned_or_excluded_and_the_unused_events_stay_retired()
    {
        var keys = typeof(PlatformHooshvareKeys)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();

        keys.Count.ShouldBe(PlatformHooshvareOwnership.Seeded.Count + PlatformHooshvareOwnership.Exclusions.Count);
        foreach (var key in keys)
        {
            var seeded = PlatformHooshvareOwnership.Seeded.SingleOrDefault(item => item.Key == key);
            if (PlatformHooshvareOwnership.Exclusions.TryGetValue(key, out var reason))
            {
                seeded.ShouldBeNull();
                reason.ShouldNotBeNullOrWhiteSpace();
                continue;
            }

            seeded.ShouldNotBeNull();
            ProductAgentDirectory.Owners(seeded).ShouldNotBeEmpty();
        }

        var coach = new AgentCatalogHooshvare
        {
            Key = PlatformHooshvareKeys.HooshvareCoach,
            SourceModule = "SufiAI",
            Kind = HooshvareKind.Assistant
        };
        ProductAgentDirectory.Owners(coach).ShouldBeEmpty();

        HooshvareKindAgentDecision.Kind.ShouldBe(HooshvareKind.Agent);
        HooshvareKindAgentDecision.AgentKey.ShouldBe(ProductAgentKeys.Chat);
        HooshvareKindAgentDecision.Fate.ShouldBe("Used by the Chat Agent.");
        HooshvareInvocationEtoDecision.Fate.ShouldBe("Retired");
        HooshvareInvocationEtoDecision.RequestedEventName.ShouldBe("SufiAI.Hooshvare.InvocationRequested");
        HooshvareInvocationEtoDecision.ResponseEventName.ShouldBe("SufiAI.Hooshvare.ResponseReady");
    }

    [Fact]
    public void A_long_reply_keeps_the_outcome_and_truncates_the_audit_detail()
    {
        var run = Run(1);
        var token = run.AcquireLease("worker");
        var reply = new string('م', 3936);
        run.CompleteStep(1, reply, "worker", token, Now, Guids).ShouldBeTrue();
        run.Status.ShouldBe(AgentRunStatus.Completed);
        run.Outcome.ShouldBe(reply);

        var detail = run.AuditTrail.Single(entry => entry.Action == "Completed").Detail;
        detail.ShouldNotBeNull();
        detail!.Length.ShouldBe(AgentFoundationsConsts.MaxAuditDetailLength);
        detail.ShouldEndWith("…");
        detail.ShouldStartWith(reply[..20]);
    }

    [Fact]
    public void An_audit_failure_does_not_fail_the_method_that_returns_the_reply()
    {
        var source = File.ReadAllText(FindOrchestrator());
        var finish = source.IndexOf("private void Finish(", StringComparison.Ordinal);
        var save = source.IndexOf("private async Task SaveAsync(", finish, StringComparison.Ordinal);
        var next = source.IndexOf("private async Task<AgentRun?>", save, StringComparison.Ordinal);
        var finishBody = source[finish..save];
        var saveBody = source[save..next];
        finishBody.ShouldContain("The reply is kept.");
        finishBody.ShouldContain("ex is not BusinessException");
        saveBody.ShouldContain("The reply is kept.");
    }

    private static string FindOrchestrator()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return Path.Combine(
            dir!.FullName,
            "modules",
            "ai-hooshvare",
            "src",
            "SufiChain.SufiPlatform.SufiAI.Hooshvare.Application",
            "Agents",
            "ChatAgentOrchestratorAppService.cs");
    }

    private static void AssertPaused(AgentToolModel tool, AgentToolApprovalList rules)
    {
        var executed = false;
        var decision = AgentToolGate.Evaluate(AgentAccessLevel.Full, tool, rules, Empty(), Empty(), null);
        decision.Kind.ShouldBe(AgentToolDecisionKind.PausedForApproval);
        AgentToolGate.TryExecute(decision, () => executed = true).ShouldBeFalse();
        executed.ShouldBeFalse();
    }

    private static void Accept(string from, string to, string[] path, int delegations)
    {
        var result = ProductAgentDirectory.TryHandoff(from, to, path, delegations);
        result.Accepted.ShouldBeTrue();
        result.Reason.ShouldNotBeNullOrWhiteSpace();
    }

    private static void Refuse(
        string from,
        string to,
        string[] path,
        int delegations,
        string expected,
        string[]? disabled = null,
        string[]? failed = null)
    {
        var result = ProductAgentDirectory.TryHandoff(
            from,
            to,
            path,
            delegations,
            disabled == null ? null : new HashSet<string>(disabled, StringComparer.Ordinal),
            failed == null ? null : new HashSet<string>(failed, StringComparer.Ordinal));
        result.Accepted.ShouldBeFalse();
        result.Refusal.ShouldNotBeNull();
        result.Refusal.ShouldContain(expected);
    }

    private static AgentToolModel Tool(string name)
    {
        var known = McpToolClassification.KnownTools.Single(item => item.Name == name);
        return McpToolClassification.Describe(known.Name, known.ReadOnly);
    }

    private static AgentToolModel Synthetic(string name, string category)
    {
        return new AgentToolModel
        {
            Name = name,
            Effect = McpToolEffect.Write,
            Category = category,
            DescriptionIsTrusted = false
        };
    }

    [Fact]
    public void Agents_feature_defaults_off_for_every_edition()
    {
        var context = new FeatureDefinitionContext();
        new SufiAiHooshvaresFeatureDefinitionProvider().Define(context);
        var group = context.GetGroupOrNull(SufiAiHooshvaresFeatures.GroupName);
        group.ShouldNotBeNull();
        var feature = group!.Features.Single(item => item.Name == SufiAiHooshvaresFeatures.Agents);
        feature.DefaultValue.ShouldBe("false");
        SufiAiHooshvaresFeatures.AgentsDefaultValue.ShouldBe("false");
    }

    private static HashSet<string> Empty()
    {
        return new HashSet<string>(StringComparer.Ordinal);
    }

    private static AgentRun Run(int steps, int maxRetries = 1, IReadOnlyList<AgentRunStepKind>? stepKinds = null)
    {
        return new AgentRun(Guids.Create(), Guids.Create(), Guids.Create(), "request", ProductAgentKeys.Cms, steps, maxRetries, Guids, "request-key", stepKinds);
    }
}
