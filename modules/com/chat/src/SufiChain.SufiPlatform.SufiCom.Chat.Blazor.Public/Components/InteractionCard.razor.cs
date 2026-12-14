using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class InteractionCard
{
    private string? _custom;

    [Parameter]
    public string? Prompt { get; set; }

    [Parameter]
    public bool ShowPrompt { get; set; } = true;

    [Parameter]
    public Guid? MessageId { get; set; }

    [Parameter]
    public bool AllowCustomAnswer { get; set; }

    [Parameter]
    public bool FileId { get; set; }

    [Parameter]
    public bool IsAnswered { get; set; }

    [Parameter]
    public string? SelectedReplyValue { get; set; }

    [Parameter]
    public string? AnswerText { get; set; }

    [Parameter]
    public IReadOnlyList<ChatMessageQuestionReplyMetadata> Replies { get; set; } = Array.Empty<ChatMessageQuestionReplyMetadata>();

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback<ChatQuestionCardAnswer> OnAnswer { get; set; }

    protected string Dir => CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft ? "rtl" : "ltr";

    protected bool CanAnswer => !Disabled && !IsAnswered && OnAnswer.HasDelegate;

    protected string SelectedLabel =>
        Replies.FirstOrDefault(reply => string.Equals(reply.Value, SelectedReplyValue, StringComparison.OrdinalIgnoreCase))?.Label
        ?? SelectedReplyValue
        ?? string.Empty;

    protected Task ChooseAsync(string value)
    {
        return OnAnswer.InvokeAsync(new ChatQuestionCardAnswer
        {
            MessageId = MessageId ?? Guid.Empty,
            SelectedReplyValue = value
        });
    }

    protected Task SendCustomAsync()
    {
        var text = string.IsNullOrWhiteSpace(_custom) ? null : _custom.Trim();
        return OnAnswer.InvokeAsync(new ChatQuestionCardAnswer
        {
            MessageId = MessageId ?? Guid.Empty,
            CustomText = text,
            IsCustomAnswer = AllowCustomAnswer && !FileId
        });
    }
}
