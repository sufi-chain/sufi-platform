namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{
    public class HooshvareContextOptions
    {
        public int WarningPercent { get; set; } = 70;
        public int SummarizePercent { get; set; } = 85;
        public int HardStopPercent { get; set; } = 95;
    }

    public class HooshvareAuditOptions
    {
        public const int DefaultMaximumExactPayloadLength = 65_536;

        public bool EnableExactLlmPayloadLogs { get; set; }
        public bool ExactPayloadLogsAllowedInProduction { get; set; }
        public int MaximumExactPayloadLength { get; set; } = DefaultMaximumExactPayloadLength;
        public string? LogDirectory { get; set; }
    }
}
