using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Messages;

public class HooshvareTurnDeadlineTests
{
    [Fact]
    public void Zero_does_not_apply_a_sixty_second_cutoff()
    {
        HooshvareTurnDeadline.DefaultSeconds.ShouldBe(0);
        HooshvareTurnDeadline.Resolve(0).ShouldBe(0);
        HooshvareTurnDeadline.Resolve(90).ShouldBe(90);
        ChatAssistantTurnBudget.Resolve(0, null).ShouldBe(0);
        ChatAssistantTurnBudget.Resolve(0, "0").ShouldBe(0);
        ChatAssistantTurnBudget.Resolve(0, "90").ShouldBe(90);
        ChatAssistantTurnBudget.Resolve(30, "90").ShouldBe(30);
    }

    [Fact]
    public async Task Zero_does_not_cancel_a_provider_slower_than_the_old_sixty_second_cap()
    {
        using var deadline = HooshvareTurnDeadline.Link(CancellationToken.None, HooshvareTurnDeadline.Resolve(0));
        await Task.Delay(TimeSpan.FromMilliseconds(200), deadline.Token);
        deadline.IsCancellationRequested.ShouldBeFalse();
    }

    [Fact]
    public async Task The_linked_token_cancels_a_slow_provider_and_its_retries()
    {
        using var deadline = HooshvareTurnDeadline.Link(CancellationToken.None, 1);
        var attempts = 0;

        var error = await Should.ThrowAsync<OperationCanceledException>(async () =>
        {
            for (var retry = 0; retry < 4; retry++)
            {
                attempts++;
                await Task.Delay(TimeSpan.FromSeconds(30), deadline.Token);
            }
        });

        error.ShouldNotBeNull();
        attempts.ShouldBe(1);
        deadline.IsCancellationRequested.ShouldBeTrue();
    }
}
