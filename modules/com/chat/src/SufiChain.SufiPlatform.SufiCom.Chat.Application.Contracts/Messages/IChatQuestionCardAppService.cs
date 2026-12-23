using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public interface IChatQuestionCardAppService : IApplicationService
{
    Task<ChatMessageDto> RaiseAsync(RaiseChatQuestionCardInput input);

    Task<ChatMessageDto> AnswerAsync(AnswerChatQuestionCardInput input);

    Task<List<ChatQuestionCardDto>> GetBySessionAsync(Guid sessionId);
}

public class RaiseChatQuestionCardInput
{
    public Guid SessionId { get; set; }

    public string Prompt { get; set; } = string.Empty;

    public ChatQuestionCardKind Kind { get; set; }

    public string Culture { get; set; } = string.Empty;

    public bool AllowCustomAnswer { get; set; }

    public List<ChatQuestionReplyInput> Replies { get; set; } = new();
}

public class ChatQuestionReplyInput
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}

public class AnswerChatQuestionCardInput
{
    public Guid MessageId { get; set; }

    public string? SelectedReplyValue { get; set; }

    public string? CustomText { get; set; }
}

public class ChatQuestionCardDto
{
    public Guid Id { get; set; }

    public Guid MessageId { get; set; }

    public string Question { get; set; } = string.Empty;

    public bool AllowCustomAnswer { get; set; }

    public bool IsAnswered { get; set; }

    public string? AnswerText { get; set; }

    public string? SelectedReplyValue { get; set; }

    public List<ChatQuestionReplyDto> Replies { get; set; } = new();
}

public class ChatQuestionReplyDto
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}

public enum ChatQuestionCardKind
{
    FreeText = 0,
    Choice = 1,
    YesNo = 2
}
