namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

/// <summary>
/// How the shared question engine chooses the next prompt.
/// </summary>
public enum QuestionRunMode
{
    /// <summary>Authored bot intake tree.</summary>
    ScriptedFlow = 0,

    /// <summary>Walk a SufiForms definition field by field.</summary>
    FormDriven = 1,

    /// <summary>Ad-hoc questions supplied by an agent.</summary>
    AgentDriven = 2
}

/// <summary>
/// What a matching question rule does. Next matches the ChatBot branch core.
/// Skip and Show are the form-driven visibility actions.
/// </summary>
public enum QuestionRuleAction
{
    Next = 0,
    Skip = 1,
    Show = 2
}
