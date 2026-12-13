using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardCardLayoutDto
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public Guid ProjectId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public TicketBoardCardLayoutMode Mode { get; set; }

    public List<TicketBoardCardFieldDto> Fields { get; set; } = [];

    public List<TicketCardCustomFieldDefinitionDto> AvailableCustomFields { get; set; } = [];
}

public class TicketBoardCardFieldDto
{
    public Guid Id { get; set; }

    public string FieldKey { get; set; } = string.Empty;

    public TicketBoardCardFieldSource Source { get; set; }

    public int SortOrder { get; set; }

    public bool IsVisible { get; set; }
}

public class TicketCardCustomFieldDefinitionDto
{
    public string Key { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
}

public class CreateTicketBoardCardLayoutInput
{
    public Guid BoardId { get; set; }

    public Guid ProjectId { get; set; }

    public string? DisplayName { get; set; }

    public TicketBoardCardLayoutMode Mode { get; set; } = TicketBoardCardLayoutMode.Detailed;
}

public class UpdateTicketBoardCardLayoutInput
{
    public string DisplayName { get; set; } = string.Empty;

    public TicketBoardCardLayoutMode Mode { get; set; }

    public List<TicketBoardCardFieldInput> Fields { get; set; } = [];
}

public class TicketBoardCardFieldInput
{
    public string FieldKey { get; set; } = string.Empty;

    public TicketBoardCardFieldSource Source { get; set; }

    public int SortOrder { get; set; }

    public bool IsVisible { get; set; } = true;
}

public class GetOrCreateTicketBoardCardLayoutInput
{
    public Guid BoardId { get; set; }

    public Guid ProjectId { get; set; }

    public string? DisplayName { get; set; }
}

public class GetTicketBoardCardsInput
{
    public Guid BoardId { get; set; }

    public Guid ProjectId { get; set; }

    public List<Guid> TicketIds { get; set; } = [];
}

public class TicketBoardCardsDto
{
    public TicketBoardCardLayoutDto Layout { get; set; } = new();

    public List<TicketBoardCardModelDto> Cards { get; set; } = [];
}

public class TicketBoardCardModelDto
{
    public Guid TicketId { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? TypeIcon { get; set; }

    public string? TypeName { get; set; }

    public TicketPriority Priority { get; set; }

    public Guid? AssignedAgentId { get; set; }

    public string? AssigneeName { get; set; }

    public DateTime? DueDate { get; set; }

    public List<string> Labels { get; set; } = [];

    public decimal? EstimatePoints { get; set; }

    public int? RemainingEstimateMinutes { get; set; }

    public TicketSlaStatus SlaStatus { get; set; }

    public DateTime? SlaDueAt { get; set; }

    public Dictionary<string, string?> CustomFields { get; set; } = new();

    /// <summary>Issue links touching this ticket. Zero when the card has none.</summary>
    public int LinkCount { get; set; }
}
