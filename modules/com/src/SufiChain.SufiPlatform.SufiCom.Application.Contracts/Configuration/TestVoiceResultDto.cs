namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class TestVoiceResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? ExternalId { get; set; }
    public string? ErrorDetails { get; set; }
}
