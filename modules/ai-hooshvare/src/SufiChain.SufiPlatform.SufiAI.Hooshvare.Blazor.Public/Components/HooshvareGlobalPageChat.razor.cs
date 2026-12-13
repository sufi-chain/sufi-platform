using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

/// <summary>
/// Page hooshvare chat. It uses the hooshvare runtime, not the Chat Agent decision loop.
/// A question card in the session is answered with the same button call as the agent page.
/// </summary>
public partial class HooshvareGlobalPageChat
{
    [Parameter, EditorRequired] public GlobalAiAgentChoice Hooshvare { get; set; } = default!;
    [Parameter] public string PagePath { get; set; } = "/";

    [Inject] protected IHooshvareRuntimeAppService Runtime { get; set; } = default!;
    [Inject] protected IChatMessageAppService Messages { get; set; } = default!;
    [Inject] protected IChatQuestionCardAppService QuestionCards { get; set; } = default!;
    [Inject] protected GlobalAiLauncherState LauncherState { get; set; } = default!;

    private ChatMessengerState _transcript = new();
    private Guid? _sessionId;
    private bool _sending;

    protected override void OnParametersSet()
    {
        _transcript = LauncherState.TranscriptFor(Hooshvare.Id);
        _sessionId = LauncherState.SessionFor(Hooshvare.Id);
    }

    private async Task OnSendMessageAsync(ChatComposerSendRequest request)
    {
        if (_sending || string.IsNullOrWhiteSpace(request.Body))
        {
            return;
        }

        var prompt = request.Body.Trim();
        var history = _transcript.Messages
            .Select(message => new HooshvareChatMessageDto
            {
                Role = message.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",
                Content = message.Body
            })
            .ToList();
        _transcript.ClearDraft();
        _transcript.IsSendingMessage = true;
        _transcript.IsWaitingForAiResponse = true;
        _transcript.NotifyStateChanged();
        _sending = true;
        var userMessage = AddLocalMessage(prompt, ChatMessageSenderKind.Operator);

        try
        {
            var result = await Runtime.SendAsync(new HooshvareRuntimeRequestDto
            {
                HooshvareId = Hooshvare.Id,
                Message = prompt,
                ConversationHistory = history,
                SessionId = _sessionId,
                PersistChatSession = true,
                MetadataJson = HooshvareRequestContextMetadata.BuildJson(GlobalAiLauncherPolicy.PageContext(PagePath))
            });
            if (result.SessionId is Guid sessionId)
            {
                _sessionId = sessionId;
                LauncherState.RememberSession(Hooshvare.Id, sessionId);
            }

            await MergeServerMessagesAsync();
            _transcript.IsWaitingForAiResponse = false;
        }
        catch (Exception)
        {
            _transcript.Messages.Remove(userMessage);
            _transcript.DraftMessage = request.Body;
            _transcript.IsWaitingForAiResponse = false;
        }
        finally
        {
            _sending = false;
            _transcript.IsSendingMessage = false;
            _transcript.NotifyStateChanged();
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task OnAnswerQuestionAsync(AnswerChatQuestionCardInput input)
    {
        if (_sending)
        {
            return;
        }

        _sending = true;
        _transcript.IsWaitingForAiResponse = true;
        _transcript.NotifyStateChanged();
        try
        {
            await QuestionCards.AnswerAsync(input);
            var answer = !string.IsNullOrWhiteSpace(input.CustomText)
                ? input.CustomText.Trim()
                : input.SelectedReplyValue?.Trim();
            if (!string.IsNullOrWhiteSpace(answer))
            {
                var history = _transcript.Messages
                    .Select(message => new HooshvareChatMessageDto
                    {
                        Role = message.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",
                        Content = message.Body
                    })
                    .ToList();
                history.Add(new HooshvareChatMessageDto { Role = "user", Content = answer });
                AddLocalMessage(answer, ChatMessageSenderKind.Operator);
                var result = await Runtime.SendAsync(new HooshvareRuntimeRequestDto
                {
                    HooshvareId = Hooshvare.Id,
                    Message = answer,
                    ConversationHistory = history,
                    SessionId = _sessionId,
                    PersistChatSession = true,
                    MetadataJson = HooshvareRequestContextMetadata.BuildJson(GlobalAiLauncherPolicy.PageContext(PagePath))
                });
                if (result.SessionId is Guid sessionId)
                {
                    _sessionId = sessionId;
                    LauncherState.RememberSession(Hooshvare.Id, sessionId);
                }
            }

            await MergeServerMessagesAsync();
            _transcript.IsWaitingForAiResponse = false;
        }
        catch (Exception)
        {
            _transcript.IsWaitingForAiResponse = false;
        }
        finally
        {
            _sending = false;
            _transcript.NotifyStateChanged();
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task MergeServerMessagesAsync()
    {
        if (!_sessionId.HasValue)
        {
            return;
        }

        var page = await Messages.GetListAsync(new GetChatMessageListInput
        {
            SessionId = _sessionId.Value,
            MaxResultCount = 100
        });
        _transcript.MergeServerMessages(page.Items);
    }

    private ChatMessageDto AddLocalMessage(string body, ChatMessageSenderKind senderKind)
    {
        var message = new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            Body = body,
            SenderKind = senderKind,
            CreationTime = DateTime.UtcNow
        };
        if (senderKind == ChatMessageSenderKind.Operator)
        {
            message.ExtraProperties[ChatMessageExtraPropertyKeys.ClientMessageId] = message.Id.ToString("D");
        }

        _transcript.Messages.Add(message);
        return message;
    }
}
