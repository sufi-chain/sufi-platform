using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using Shouldly;
using Volo.Abp.Guids;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

public class LiveAgentRunResumeTests
{
    private static readonly IGuidGenerator Guids = SimpleGuidGenerator.Instance;

    private static readonly DateTime Now = new(2026, 11, 8, 10, 40, 0, DateTimeKind.Utc);

    [Fact]
    public void Approval_runs_the_paused_tool_once_and_rejection_does_not()
    {
        var tenant = Guid.NewGuid();
        var user = Guid.NewGuid();
        var payload = LiveAgentRunResume.BuildPayload("contacts.send_onboarding_otp", "workspace", "Full", null, "{\"to\":\"09120000000\"}");
        payload.ShouldNotBeNull();

        var approved = Open(tenant, user, "live-approve");
        LiveAgentRunResume.TrySuspend(approved, "contacts.send_onboarding_otp", payload!, Now, Guids).ShouldBeTrue();
        approved.Status.ShouldBe(AgentRunStatus.Suspended);
        approved.PendingApprovalToolName.ShouldBe("contacts.send_onboarding_otp");

        var cms = Open(tenant, user, "live-cms");
        LiveAgentRunResume.TrySuspend(cms, "cms.publish_page", payload!, Now, Guids).ShouldBeFalse();
        cms.Status.ShouldBe(AgentRunStatus.Running);

        LiveAgentRunResume.Approve(approved, Now, Guids);
        approved.Status.ShouldBe(AgentRunStatus.Running);
        LiveAgentRunResume.CompleteApproved(approved, "sent", Now, Guids).ShouldBe("sent");
        approved.Status.ShouldBe(AgentRunStatus.Completed);

        var replayed = 0;
        approved.TryApplyApprovedSideEffect(Guids.Create(), () =>
        {
            replayed++;
            return "again";
        }).ShouldBe("sent");
        replayed.ShouldBe(0);

        var rejected = Open(tenant, user, "live-reject");
        LiveAgentRunResume.TrySuspend(rejected, "calendar.create_event", payload!, Now, Guids).ShouldBeTrue();
        LiveAgentRunResume.Reject(rejected, Now, Guids);
        rejected.Status.ShouldBe(AgentRunStatus.Failed);
        rejected.AuditTrail.ShouldContain(entry => entry.Action == "Rejected");
        rejected.TryApplyApprovedSideEffect(Guids.Create(), () => "no").ShouldBeNull();

        var subject = AgentMemorySubject.User(user);
        var catalog = new AgentMemoryCatalog();
        catalog.SetShared(tenant, approved.Id, subject, LiveAgentRunResume.RequestMemoryKey, "send the note");
        catalog.SetShared(tenant, approved.Id, subject, LiveAgentRunResume.ToolResultMemoryKey, "sent");
        catalog.GetShared(tenant, approved.Id, LiveAgentRunResume.ToolResultMemoryKey).ShouldBe("sent");
        catalog.GetShared(Guid.NewGuid(), approved.Id, LiveAgentRunResume.ToolResultMemoryKey).ShouldBeNull();
        catalog.GetShared(tenant, rejected.Id, LiveAgentRunResume.ToolResultMemoryKey).ShouldBeNull();
    }

    private static AgentRun Open(Guid? tenantId, Guid? userId, string idempotencyKey)
    {
        return LiveAgentRunResume.Open(Guids.Create(), tenantId, userId, "send the note", "helpdesk", Guids, idempotencyKey);
    }
}
