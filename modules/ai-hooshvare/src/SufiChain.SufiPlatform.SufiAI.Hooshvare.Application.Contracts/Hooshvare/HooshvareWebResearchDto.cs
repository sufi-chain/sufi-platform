namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareWebSourceDto
{
    public int Index { get; set; }
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string? Snippet { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public bool Fetched { get; set; }
    public bool ContentTruncated { get; set; }
}

public class HooshvareWebResearchDto
{
    public bool Attempted { get; set; }
    public bool Used { get; set; }
    public string? FailureCode { get; set; }
    public string? TriggerReason { get; set; }
    public long DurationMilliseconds { get; set; }
    public int FetchSuccessCount { get; set; }
    public int FetchFailureCount { get; set; }
    public List<HooshvareWebSourceDto> Sources { get; set; } = new();
}
