using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public interface ITicketBoardAppService : IApplicationService
{
    Task<List<TicketBoardDto>> GetListAsync(Guid projectId);

    Task<TicketBoardDto> GetAsync(Guid id);

    Task<TicketBoardDto> CreateAsync(SaveTicketBoardInput input);

    Task<TicketBoardDto> UpdateAsync(Guid id, SaveTicketBoardInput input);

    Task<TicketBoardDto> SaveQueryAsync(Guid id, SaveTicketBoardQueryInput input);

    Task DeleteAsync(Guid id);

    Task<TicketBoardDto> CopyToProjectAsync(Guid id, CopyTicketBoardInput input);
}

public class CopyTicketBoardInput
{
    public Guid TargetProjectId { get; set; }
}

public class TicketBoardDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Query { get; set; }

    public bool IsDefault { get; set; }

    public TicketBoardKind Kind { get; set; }

    public List<TicketBoardColumnDto> Columns { get; set; } = [];
}

public class TicketBoardColumnDto
{
    public Guid Id { get; set; }

    public Guid WorkflowStatusId { get; set; }

    public string? Name { get; set; }

    public int SortOrder { get; set; }

    public int? WipLimit { get; set; }

    public TicketBoardWipMode WipMode { get; set; } = TicketBoardWipMode.Warn;
}

public class SaveTicketBoardQueryInput
{
    [StringLength(TicketingConsts.MaxBoardQueryLength)]
    public string? Query { get; set; }
}

public class SaveTicketBoardInput
{
    public Guid ProjectId { get; set; }

    [Required]
    [StringLength(TicketingConsts.MaxWorkflowNameLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(TicketingConsts.MaxBoardQueryLength)]
    public string? Query { get; set; }

    public bool IsDefault { get; set; }

    public TicketBoardKind Kind { get; set; }

    public List<SaveTicketBoardColumnInput> Columns { get; set; } = [];
}

public class SaveTicketBoardColumnInput
{
    public Guid? Id { get; set; }

    public Guid WorkflowStatusId { get; set; }

    [StringLength(TicketingConsts.MaxWorkflowNameLength)]
    public string? Name { get; set; }

    public int SortOrder { get; set; }

    public int? WipLimit { get; set; }

    public TicketBoardWipMode WipMode { get; set; } = TicketBoardWipMode.Warn;
}
