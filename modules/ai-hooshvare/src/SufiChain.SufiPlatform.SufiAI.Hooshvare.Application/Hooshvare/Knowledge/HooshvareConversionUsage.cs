namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;

/// <summary>
/// Model usage accumulated while converting one file. Handlers run sequentially per file, so this is not thread-safe.
/// </summary>
public class HooshvareConversionUsage
{
    public int ModelCalls { get; private set; }

    public long InputTokens { get; private set; }

    public long OutputTokens { get; private set; }

    public long TotalTokens { get; private set; }

    /// <summary>Pages or images that were not read by vision because a limit in <see cref="HooshvareKnowledgeOptions"/> was reached.</summary>
    public int SkippedParts { get; private set; }

    public void AddCall(int? inputTokens, int? outputTokens, int? totalTokens)
    {
        ModelCalls++;
        InputTokens += inputTokens ?? 0;
        OutputTokens += outputTokens ?? 0;
        TotalTokens += totalTokens ?? (inputTokens ?? 0) + (outputTokens ?? 0);
    }

    public void AddSkipped() => SkippedParts++;
}
