namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Reports;

public class TicketReportSummaryDto
{
    public long Total { get; set; }

    public List<TicketReportCountDto> ByStatus { get; set; } = new();

    public List<TicketReportCountDto> BySlaStatus { get; set; } = new();
}

public class TicketReportCountDto
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public long Count { get; set; }

    public bool IsFinal { get; set; }
}

public class GetFlowReportInput
{
    public Guid? ProjectId { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }
}

public class CumulativeFlowStatusDto
{
    public Guid StatusId { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsFinal { get; set; }
}

public class CumulativeFlowCountDto
{
    public Guid StatusId { get; set; }

    public int Count { get; set; }
}

public class CumulativeFlowDayDto
{
    public DateTime Date { get; set; }

    public List<CumulativeFlowCountDto> Counts { get; set; } = new();
}

public class CumulativeFlowReportDto
{
    public DateTime From { get; set; }

    public DateTime To { get; set; }

    public List<CumulativeFlowStatusDto> Statuses { get; set; } = new();

    public List<CumulativeFlowDayDto> Days { get; set; } = new();
}

public class CycleTimeItemDto
{
    public Guid TicketId { get; set; }

    public string Number { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; }

    public DateTime CompletedAt { get; set; }

    public int Minutes { get; set; }
}

public class CycleTimeReportDto
{
    public int CompletedCount { get; set; }

    public int? AverageMinutes { get; set; }

    public int? MedianMinutes { get; set; }

    public List<CycleTimeItemDto> Items { get; set; } = new();
}
