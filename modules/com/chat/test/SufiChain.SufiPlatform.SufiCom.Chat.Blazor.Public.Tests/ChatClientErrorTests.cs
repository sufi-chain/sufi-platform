using System.ComponentModel.DataAnnotations;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatClientErrorTests
{
    [Fact]
    public void Business_exception_uses_the_localized_code_and_hides_the_runtime_message()
    {
        var exception = new BusinessException("SufiChain.SufiPlatform.SufiWorks.LiveChat:SessionNotFound");

        var presentation = ChatClientError.Present(exception, Localize);

        Assert.Equal("Live chat session not found.", presentation.Message);
        Assert.False(presentation.LogException);
        Assert.Null(presentation.CorrelationId);
        Assert.DoesNotContain("was thrown", presentation.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(exception.Message, presentation.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Chat_code_stays_on_the_chat_text()
    {
        var exception = new BusinessException(ChatClientError.HubSessionAccessDenied);

        var presentation = ChatClientError.Present(exception, Localize);

        Assert.Equal("This chat could not be joined.", presentation.Message);
        Assert.False(presentation.LogException);
    }

    [Fact]
    public void Unknown_business_code_does_not_return_the_exception_message()
    {
        var exception = new BusinessException("Chat:MissingKey");

        var presentation = ChatClientError.Present(exception, Localize);

        Assert.True(presentation.LogException);
        Assert.Equal(ChatClientError.UnexpectedError, presentation.Code);
        Assert.Contains(presentation.CorrelationId, presentation.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(exception.Message, presentation.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unexpected_exception_returns_a_reference_and_asks_to_be_logged()
    {
        var exception = new InvalidOperationException("Object reference not set to an instance of an object.");

        var presentation = ChatClientError.Present(exception, Localize);

        Assert.True(presentation.LogException);
        Assert.False(string.IsNullOrWhiteSpace(presentation.CorrelationId));
        Assert.Contains(presentation.CorrelationId, presentation.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Object reference", presentation.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Correlation_id_is_stable_for_the_same_exception()
    {
        var exception = new InvalidOperationException("boom");

        var first = ChatClientError.Present(exception, Localize);
        var second = ChatClientError.Present(exception, Localize);

        Assert.Equal(first.CorrelationId, second.CorrelationId);
        Assert.Equal(first.Message, second.Message);
    }

    [Fact]
    public void Authored_user_friendly_message_is_kept()
    {
        var exception = new UserFriendlyException(
            "The speech service could not transcribe this recording.",
            code: "Chat:TranscriptionFailed");

        var presentation = ChatClientError.Present(exception, Localize);

        Assert.Equal("The speech service could not transcribe this recording.", presentation.Message);
        Assert.False(presentation.LogException);
    }

    [Fact]
    public void Validation_errors_are_shown_without_the_exception_text()
    {
        var exception = new AbpValidationException("File is too large.");

        var presentation = ChatClientError.Present(exception, Localize);

        Assert.Equal("File is too large.", presentation.Message);
        Assert.False(presentation.LogException);
        Assert.DoesNotContain("was thrown", presentation.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Stack_text_is_treated_as_raw()
    {
        Assert.True(ChatClientError.LooksLikeRawExceptionText(
            "NullReferenceException: Object reference not set\n   at VisitorChat.Send()"));
        Assert.False(ChatClientError.LooksLikeRawExceptionText("Live chat session not found."));
    }

    private static bool Localize(string key, object[]? arguments, out string value)
    {
        var templates = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["LiveChat:SessionNotFound"] = "Live chat session not found.",
            [ChatClientError.HubSessionAccessDenied] = "This chat could not be joined.",
            ["Chat:TranscriptionFailed"] = "The recording could not be transcribed.",
            [ChatClientError.UnexpectedError] = "Something went wrong. Please try again. Reference: {0}",
            [ChatClientError.AccessDenied] = "You do not have permission to do that."
        };

        if (!templates.TryGetValue(key, out var template))
        {
            value = string.Empty;
            return false;
        }

        value = arguments == null || arguments.Length == 0
            ? template
            : string.Format(template, arguments);
        return true;
    }

    private sealed class AbpValidationException : Exception
    {
        public AbpValidationException(string error)
            : base("Exception of type 'AbpValidationException' was thrown.")
        {
            ValidationErrors = new List<ValidationResult> { new(error) };
        }

        public List<ValidationResult> ValidationErrors { get; }
    }
}
