namespace SufiChain.SufiPlatform.SufiForms.Enums;

/// <summary>
/// What a matching form branch rule does. The condition kinds are the ChatBot branching core.
/// </summary>
public enum FormBranchAction
{
    /// <summary>Show the field or page that owns the rule.</summary>
    Show = 0,

    /// <summary>Skip the field or page that owns the rule.</summary>
    Skip = 1,

    /// <summary>Go to <c>TargetKey</c>. A null target ends the form, the same as a null ChatBot next step.</summary>
    Next = 2
}
