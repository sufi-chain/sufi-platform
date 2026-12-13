using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Components;

public partial class BotConversationPane
{
    [Inject]
    protected IBotConversationOrchestrator Orchestrator { get; set; } = default!;

    [Parameter]
    public string? BindingKey { get; set; }

    [Parameter]
    public Guid? FormDefinitionId { get; set; }

    [Parameter]
    public string? ModeName { get; set; }

    private PublicBotTurnDto? _turn;
    private string _visitorId = Guid.NewGuid().ToString("N");
    private string? _startedKey;
    private string? _startError;

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrWhiteSpace(BindingKey))
        {
            return;
        }

        var startKey = $"{BindingKey}|{FormDefinitionId}|{ModeName}";
        if (_startedKey == startKey)
        {
            return;
        }

        _startedKey = startKey;
        _startError = null;
        _turn = null;
        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                _turn = await Orchestrator.StartAsync(new StartPublicBotInput
                {
                    BindingKey = BindingKey.Trim(),
                    AnonymousVisitorId = _visitorId,
                    Mode = ParseMode(),
                    FormDefinitionId = FormDefinitionId
                });
                if (_turn.StepCount == 0)
                {
                    _startError = L["ChatBot:FormCatalogUnavailable"];
                }
                else if (!string.IsNullOrWhiteSpace(_turn.AnonymousVisitorId))
                {
                    _visitorId = _turn.AnonymousVisitorId;
                }
            }
            catch (Volo.Abp.BusinessException ex)
            {
                _startError = L[ex.Code ?? "ChatBot:FormCatalogUnavailable"];
                throw;
            }
        }, "bot-start");
    }

    protected async Task AnswerAsync(PublicBotQuestionCardDto card, ChatQuestionCardAnswer answer)
    {
        if (_turn == null || card.IsAnswered)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _turn = await Orchestrator.MessageAsync(new PublicBotMessageInput
            {
                BotSessionId = _turn.BotSessionId,
                StepKey = card.StepKey,
                SelectedOptionValue = answer.SelectedReplyValue,
                AnswerText = answer.CustomText,
                IsCustomAnswer = answer.IsCustomAnswer || card.StepType == BotIntakeStepType.FileUpload,
                QuestionMessageId = card.MessageId ?? (answer.MessageId == Guid.Empty ? null : answer.MessageId),
                AnonymousVisitorId = _visitorId
            });
        }, "bot-answer");
    }

    protected static IReadOnlyList<ChatMessageQuestionReplyMetadata> ToReplies(PublicBotQuestionCardDto card)
    {
        return card.Replies.Select(reply => new ChatMessageQuestionReplyMetadata
        {
            Value = reply.Value,
            Label = reply.Label
        }).ToList();
    }

    private QuestionRunMode ParseMode()
    {
        return string.Equals(ModeName, "form", StringComparison.OrdinalIgnoreCase)
            ? QuestionRunMode.FormDriven
            : QuestionRunMode.ScriptedFlow;
    }
}
