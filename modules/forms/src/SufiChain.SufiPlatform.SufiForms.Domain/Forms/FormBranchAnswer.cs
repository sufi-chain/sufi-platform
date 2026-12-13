namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// One answered field used by <see cref="FormBranchNavigator"/>. This is the model input, not the chat runtime.
/// </summary>
public class FormBranchAnswer
{
    public FormBranchAnswer(string fieldKey, string? answerText, string? selectedOptionValue, bool isCustomAnswer)
    {
        FieldKey = fieldKey;
        AnswerText = answerText;
        SelectedOptionValue = selectedOptionValue;
        IsCustomAnswer = isCustomAnswer;
    }

    public string FieldKey { get; }

    public string? AnswerText { get; }

    public string? SelectedOptionValue { get; }

    public bool IsCustomAnswer { get; }
}
