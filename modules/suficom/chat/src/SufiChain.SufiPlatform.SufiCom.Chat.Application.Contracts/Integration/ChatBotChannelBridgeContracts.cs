using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiCom;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Integration;

/// <summary>
/// Trusted chat operations for the bot orchestrator. Not an HTTP API.
/// Anonymous visitors must not call ingest directly.
/// </summary>
public interface IChatBotChannelBridge
{
    Task LinkChatBotAsync(Guid sessionId, Guid botDefinitionId, string questionMode, Guid? formDefinitionId);

    Task<ChatBotLinkContext?> FindChatBotLinkAsync(Guid sessionId);

    Task<Guid> PostQuestionCardAsync(PostQuestionCardInput input);

    Task RecordQuestionAnswerAsync(RecordQuestionAnswerInput input);

    Task CloseSessionAsync(Guid sessionId);

    Task<Guid?> FindSessionIdByExternalThreadAsync(string connectorName, string externalThreadId);

    Task SetConnectorThreadAsync(Guid sessionId, string connectorName, string externalThreadId);

    /// <summary>
    /// Posts a plain assistant message. Chat uses <c>ChatMessageSenderKind.Assistant</c> for AI text.
    /// </summary>
    Task<Guid> PostAssistantTextAsync(Guid sessionId, string body);
}

public class PostQuestionCardInput
{
    [Required]
    public Guid SessionId { get; set; }

    [Required]
    public string Question { get; set; } = string.Empty;

    public bool AllowCustomAnswer { get; set; }

    public AccessMode AccessMode { get; set; } = AccessMode.PublicAnonymous;

    public List<QuestionCardReplyInput> Replies { get; set; } = new();
}

public class QuestionCardReplyInput
{
    [Required]
    public string Value { get; set; } = string.Empty;

    [Required]
    public string Label { get; set; } = string.Empty;
}

public class ChatBotLinkContext
{
    public Guid BotDefinitionId { get; set; }

    public string QuestionMode { get; set; } = QuestionRunModeName.ScriptedFlow;

    public Guid? FormDefinitionId { get; set; }
}

public static class QuestionRunModeName
{
    public const string ScriptedFlow = "ScriptedFlow";
    public const string FormDriven = "FormDriven";
    public const string AgentDriven = "AgentDriven";
}

public class RecordQuestionAnswerInput
{
    [Required]
    public Guid MessageId { get; set; }

    public string? SelectedReplyValue { get; set; }

    public string? CustomText { get; set; }

    public string? AnonymousVisitorId { get; set; }
}
