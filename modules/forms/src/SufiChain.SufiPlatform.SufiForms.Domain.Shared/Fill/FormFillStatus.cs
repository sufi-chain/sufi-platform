namespace SufiChain.SufiPlatform.SufiForms.Fill;

/// <summary>Session states for an agent filling a form in chat.</summary>
public static class FormFillStatus
{
    public const string Filling = "Filling";

    public const string AwaitingUserInput = "AwaitingUserInput";

    public const string Submitted = "Submitted";

    public const string PausedForApproval = "PausedForApproval";
}
