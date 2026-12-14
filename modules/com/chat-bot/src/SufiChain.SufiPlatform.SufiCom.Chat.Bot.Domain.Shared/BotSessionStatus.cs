namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public enum BotSessionStatus
{
    Intake = 0,
    AwaitingUserInput = 1,
    AiActive = 2,
    HandedOff = 3,
    Completed = 4,
    Closed = 5
}
