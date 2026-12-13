using SufiChain.SufiPlatform.SufiAI;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// sufi-chain#340: statuses written to <see cref="HooshvareContextTurn.Status"/>. A turn the tool executor stopped at
/// its time or tool-round limit used to be logged as Success, which hid the timeouts from metrics.
/// </summary>
public static class HooshvareContextTurnStatuses
{
    public const string Success = "Success";
    public const string Timeout = "Timeout";
    public const string ToolLimit = "ToolLimit";

    public static string FromFinishReason(string? finishReason) => finishReason switch
    {
        AIToolLoopFinishReasons.TimeLimit => Timeout,
        AIToolLoopFinishReasons.ToolRoundLimit => ToolLimit,
        _ => Success
    };

    public static string? ErrorFor(string? finishReason) =>
        AIToolLoopFinishReasons.IsLimit(finishReason) ? AIErrorCodes.ToolLoopLimitReached : null;
}
