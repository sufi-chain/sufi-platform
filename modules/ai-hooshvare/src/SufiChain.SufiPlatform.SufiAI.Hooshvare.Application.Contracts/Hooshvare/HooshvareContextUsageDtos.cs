using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare
{
    public class HooshvareContextUsageDto
    {
        public Guid? SessionId { get; set; }
        public int UsedTokens { get; set; }
        public int MaxContextTokens { get; set; } = 200000;
        public decimal UsedPercent { get; set; }
        public string WarningState { get; set; } = "Normal";
        public int SummaryVersion { get; set; }
        public bool SummarizationRecommended { get; set; }
        public bool SummarizationRequired { get; set; }
        public List<HooshvareContextSegmentUsageDto> Segments { get; set; } = new();
    }

    public class HooshvareContextSegmentUsageDto
    {
        public string Key { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int EstimatedTokens { get; set; }
        public int SortOrder { get; set; }
        public decimal Percent { get; set; }
    }

    public class HooshvareContextSessionDto
    {
        public Guid Id { get; set; }
        public Guid HooshvareId { get; set; }
        public Guid WorkspaceId { get; set; }
        public string WorkspaceName { get; set; } = string.Empty;
        public string? Model { get; set; }
        public int MaxContextTokens { get; set; }
        public string? CurrentSummary { get; set; }
        public int SummaryVersion { get; set; }
        public HooshvareContextUsageDto Usage { get; set; } = new();
    }

    public class HooshvareContextTurnDto
    {
        public Guid Id { get; set; }
        public Guid SessionId { get; set; }
        public string? Model { get; set; }
        public bool UsedWebResearch { get; set; }
        public int WebSourceCount { get; set; }
        public bool UsedRag { get; set; }
        public bool UsedMcp { get; set; }
        public long DurationMs { get; set; }
        public string Status { get; set; } = "Success";
        public DateTime CreationTime { get; set; }
    }

    public class StartNewHooshvareContextSessionInput
    {
        public Guid HooshvareId { get; set; }
        public Guid? PreviousSessionId { get; set; }
        public bool CarrySummary { get; set; }
    }
}
