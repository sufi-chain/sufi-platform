namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public enum BotBranchConditionKind
{
    Always = 0,
    OptionEquals = 1,
    AnswerEquals = 2,
    AnswerContains = 3,
    FieldEquals = 4,
    CustomAnswer = 5
}
