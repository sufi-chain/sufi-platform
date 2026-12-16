using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Application.Tests.AI;

public class AIToolNonRetryableRefusalTests
{
    [Theory]
    [InlineData("SufiForms:AgentFillDisabled Agent form filling is off for this workspace. Turn it on under Settings > Forms.")]
    [InlineData("Feature is disabled: SufiForms.AgentFill")]
    [InlineData("AbpAuthorization:SufiForms.Records")]
    public void Config_refusals_are_non_retryable(string text)
    {
        AIToolNonRetryableRefusal.Matches(text).ShouldBeTrue();
    }

    [Fact]
    public void Transient_tool_errors_are_retryable()
    {
        AIToolNonRetryableRefusal.Matches("This tool is unavailable right now. Continue the answer without it.")
            .ShouldBeFalse();
        AIToolNonRetryableRefusal.Matches((string?)null).ShouldBeFalse();
    }
}
