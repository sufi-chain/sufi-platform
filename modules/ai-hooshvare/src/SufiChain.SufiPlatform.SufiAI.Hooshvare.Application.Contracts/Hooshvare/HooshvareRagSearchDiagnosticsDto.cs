namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public enum HooshvareRagQueryMode
{
    Raw,
    ContextualRetry,
    Planned,

    /// <summary>
    /// The planner reply was not a usable plan. Retrieval searched the current message at top K.
    /// </summary>
    Fallback
}

public static class HooshvareRagReasonCodes
{
    public const string PlannerPlanInvalid = "SufiAIHooshvare:PlannerPlanInvalid";

    public const string EmbeddingsModelNotConfigured = "AI:EmbeddingsModelNotConfigured";

    public const string EmbeddingsCredentialsMissing = "AI:EmbeddingsCredentialsMissing";

    public const string EmbeddingModelRetired = "AI:EmbeddingModelRetired";
}

public enum HooshvareRagSearchOutcome
{
    NotAttempted,
    NoMatches,
    Retrieved,
    SkippedByPlanner,
    SkippedCircuitOpen,
    Unavailable
}

public class HooshvareRagSearchDiagnosticsDto
{
    public HooshvareRagQueryMode QueryMode { get; set; }

    public HooshvareRagSearchOutcome Outcome { get; set; }

    public int AttemptCount { get; set; }

    /// <summary>
    /// Stable reason for a fallback or a configuration failure.
    /// Empty when the planner accepted or rejected the search normally.
    /// </summary>
    public string? ReasonCode { get; set; }
}
