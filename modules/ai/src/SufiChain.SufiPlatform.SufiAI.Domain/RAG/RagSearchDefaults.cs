namespace SufiChain.SufiPlatform.SufiAI.RAG;

/// <summary>
/// Similarity floor for a RAG query. The vector-store default of 0.7 is a near-duplicate cutoff.
/// A short query such as "support" or "ticket" against an indexed article often scores 0.4–0.65.
/// </summary>
public static class RagSearchDefaults
{
    public const float MinSimilarity = 0.35f;

    public static float Resolve(float? requested) =>
        requested is >= 0f and <= 1f ? requested.Value : MinSimilarity;
}
