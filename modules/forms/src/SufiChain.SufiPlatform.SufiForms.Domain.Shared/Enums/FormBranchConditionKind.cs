namespace SufiChain.SufiPlatform.SufiForms.Enums;

/// <summary>
/// Condition kinds shared with <c>BotBranchConditionKind</c>. The numeric values match that enum.
/// </summary>
public enum FormBranchConditionKind
{
    Always = 0,
    OptionEquals = 1,
    AnswerEquals = 2,
    AnswerContains = 3,
    FieldEquals = 4,
    CustomAnswer = 5
}
