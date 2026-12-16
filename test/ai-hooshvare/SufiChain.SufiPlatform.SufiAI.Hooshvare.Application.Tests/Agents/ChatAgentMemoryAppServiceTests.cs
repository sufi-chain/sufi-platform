using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class ChatAgentMemoryAppServiceTests
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public async Task Remember_records_a_user_fact_and_does_not_claim_save_on_failure()
    {
        var memory = Substitute.For<IAgentMemoryAppService>();
        memory.RetrieveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<AgentMemoryHitDto>());
        var tool = new ChatAgentMemoryAppService(memory, User());
        HooshvareToolSession.AgentKey = "home";

        var result = await tool.RememberAsync("BLUE-FALCON-14");

        result.ShouldBe(ChatAgentMemoryAppService.SavedMessage);
        await memory.Received(1).RecordFactAsync(Arg.Is<RecordAgentMemoryFactInput>(input =>
            input.Value == "BLUE-FALCON-14"
            && input.SubjectKind == AgentMemorySubjectKinds.ChatAgent
            && input.SubjectId == AgentMemorySubjectKinds.DeskSubjectId(UserId, "home")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Forget_erases_matching_facts()
    {
        var id = Guid.NewGuid();
        var memory = Substitute.For<IAgentMemoryAppService>();
        memory.RetrieveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new[]
            {
                new AgentMemoryHitDto { Id = id, Key = "user.bluefalcon14", Text = "BLUE-FALCON-14" }
            });
        var tool = new ChatAgentMemoryAppService(memory, User());
        HooshvareToolSession.AgentKey = "home";

        var result = await tool.ForgetAsync("BLUE-FALCON-14");

        result.ShouldBe(ChatAgentMemoryAppService.ForgottenMessage);
        await memory.Received(1).ForgetFactAsync(id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Forget_without_a_match_does_not_claim_success()
    {
        var memory = Substitute.For<IAgentMemoryAppService>();
        memory.RetrieveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<AgentMemoryHitDto>());
        var tool = new ChatAgentMemoryAppService(memory, User());
        HooshvareToolSession.AgentKey = "home";

        var result = await tool.ForgetAsync("missing");

        result.ShouldBe(ChatAgentMemoryAppService.MissingMessage);
        await memory.DidNotReceive().ForgetFactAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    private static ICurrentUser User()
    {
        var user = Substitute.For<ICurrentUser>();
        user.Id.Returns(UserId);
        return user;
    }
}
