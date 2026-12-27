using Shouldly;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

public class LiveChatSessionHandoffTests : AbpIntegratedTest<HelpDeskLiveChatTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    [Fact]
    public void AssignToOperator_Should_Take_The_Session()
    {
        GetRequiredService<Volo.Abp.Guids.IGuidGenerator>().Create().ShouldNotBe(Guid.Empty);
        var profile = NewProfile();
        var operatorId = Guid.NewGuid();

        profile.AssignToOperator(operatorId, LiveChatHandoffReason.OperatorClaimed, DateTime.UtcNow);

        profile.HandoffMode.ShouldBe(HandoffMode.Operator);
        profile.AssignedOperatorId.ShouldBe(operatorId);
        profile.AiWorkspaceId.ShouldBeNull();
    }

    [Fact]
    public async Task Transfer_to_another_operator_writes_an_operator_to_operator_audit()
    {
        var manager = GetRequiredService<SufiChain.SufiPlatform.SufiWorks.LiveChat.Services.LiveChatHandoffManager>();
        var profile = NewProfile();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        profile.AssignToOperator(first, LiveChatHandoffReason.OperatorClaimed, DateTime.UtcNow);

        await manager.AssignOperatorAsync(profile, second, LiveChatHandoffReason.OperatorTransferred);

        profile.AssignedOperatorId.ShouldBe(second);
        profile.HandoffMode.ShouldBe(HandoffMode.Operator);
        profile.HandoffAudits.ShouldContain(audit =>
            audit.FromMode == HandoffMode.Operator &&
            audit.ToMode == HandoffMode.Operator &&
            audit.Reason == LiveChatHandoffReason.OperatorTransferred);
    }

    [Fact]
    public void AssignToOperator_Should_Reject_An_Empty_Operator()
    {
        var profile = NewProfile();
        var error = Should.Throw<BusinessException>(() =>
            profile.AssignToOperator(Guid.Empty, LiveChatHandoffReason.OperatorClaimed, DateTime.UtcNow));
        error.Code.ShouldBe(LiveChatErrorCodes.OperatorNotAvailable);
        profile.HandoffMode.ShouldBe(HandoffMode.Waiting);
    }

    private static LiveChatSessionProfile NewProfile() =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true, "Visitor", null);
}
