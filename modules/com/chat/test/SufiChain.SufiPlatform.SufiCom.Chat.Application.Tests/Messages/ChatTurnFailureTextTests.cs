using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public class ChatTurnFailureTextTests
{
    [Fact]
    public void A_provider_401_uses_the_authorization_key_instead_of_a_blank_reply()
    {
        var key = ChatTurnFailureText.LocalizationKey(
            new BusinessException(AIErrorCodes.ProviderAuthorizationFailed));

        Assert.Equal(AIErrorCodes.ProviderAuthorizationFailed, key);
        Assert.False(string.IsNullOrWhiteSpace(key));
        Assert.NotEqual("Chat:AiReplyFailed", key);
    }

    [Theory]
    [InlineData(AIErrorCodes.ProviderRateLimited)]
    [InlineData(AIErrorCodes.ProviderUnavailable)]
    [InlineData(AIErrorCodes.ProviderRequestFailed)]
    [InlineData(AIErrorCodes.ProviderRequestFailedBrief)]
    public void Provider_failures_keep_their_localized_key(string code)
    {
        var key = ChatTurnFailureText.LocalizationKey(new BusinessException(code));

        Assert.Equal(code, key);
        Assert.StartsWith("AI:", key, StringComparison.Ordinal);
    }

    [Fact]
    public void An_invalid_provider_response_is_a_visible_provider_failure()
    {
        var key = ChatTurnFailureText.LocalizationKey(
            new BusinessException(AIHooshvareErrorCodes.McpProviderResponseInvalid),
            isAvailability: true);

        Assert.Equal("Chat:AiProviderFailed", key);
        Assert.NotEqual("Chat:AiUnavailable", key);
    }

    [Fact]
    public void An_unknown_failure_still_has_a_non_empty_chat_message()
    {
        var key = ChatTurnFailureText.LocalizationKey(new InvalidOperationException("upstream"));

        Assert.Equal("Chat:AiReplyFailed", key);
        Assert.False(string.IsNullOrWhiteSpace(key));
    }
}
