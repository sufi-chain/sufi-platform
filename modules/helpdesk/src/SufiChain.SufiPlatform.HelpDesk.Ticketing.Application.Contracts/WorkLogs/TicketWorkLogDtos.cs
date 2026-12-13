using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;

public class TicketWorkLogDto
{
    public Guid Id { get; set; }

    public Guid TicketId { get; set; }

    public string TicketNumber { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public Guid? ProjectId { get; set; }

    public Guid UserId { get; set; }

    public DateTime WorkDate { get; set; }

    public int Minutes { get; set; }

    public string? Note { get; set; }
}

public class TicketTimeSummaryDto
{
    public Guid TicketId { get; set; }

    public int? RemainingEstimateMinutes { get; set; }

    public int TimeSpentMinutes { get; set; }

    public List<TicketWorkLogDto> Logs { get; set; } = new();
}

public class CreateTicketWorkLogInput
{
    public Guid? UserId { get; set; }

    public DateTime WorkDate { get; set; }

    public int Minutes { get; set; }

    [StringLength(TicketingConsts.MaxWorkLogNoteLength)]
    public string? Note { get; set; }

    public bool SetRemainingEstimate { get; set; }

    public int? RemainingEstimateMinutes { get; set; }
}

public class UpdateTicketWorkLogInput
{
    public DateTime WorkDate { get; set; }

    public int Minutes { get; set; }

    [StringLength(TicketingConsts.MaxWorkLogNoteLength)]
    public string? Note { get; set; }

    public bool SetRemainingEstimate { get; set; }

    public int? RemainingEstimateMinutes { get; set; }
}

public class SetRemainingEstimateInput
{
    public int? Minutes { get; set; }
}

public class GetTicketTimesheetInput
{
    public Guid? UserId { get; set; }

    public Guid? ProjectId { get; set; }

    public DateTime From { get; set; }

    public DateTime To { get; set; }
}

public class TicketTimesheetBucketDto
{
    public string Key { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public int Minutes { get; set; }
}

public class TicketTimesheetDto
{
    public Guid UserId { get; set; }

    public DateTime From { get; set; }

    public DateTime To { get; set; }

    public int TotalMinutes { get; set; }

    public int TicketCount { get; set; }

    public List<TicketTimesheetBucketDto> ByDay { get; set; } = new();

    public List<TicketTimesheetBucketDto> ByTicket { get; set; } = new();

    public List<TicketTimesheetBucketDto> ByProject { get; set; } = new();

    public List<TicketTimesheetBucketDto> ByUser { get; set; } = new();

    public List<TicketWorkLogDto> Rows { get; set; } = new();
}
