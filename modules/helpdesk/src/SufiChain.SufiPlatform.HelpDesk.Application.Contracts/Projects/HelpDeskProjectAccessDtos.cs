using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public class HelpDeskProjectAccessGrantDto : EntityDto<Guid>
{
    public Guid ProjectId { get; set; }

    public HelpDeskProjectAccessPrincipalKind PrincipalKind { get; set; }

    public Guid PrincipalId { get; set; }

    public string? PrincipalDisplayName { get; set; }

    public bool PrincipalMissing { get; set; }
}

public class GrantHelpDeskProjectAccessInput
{
    public HelpDeskProjectAccessPrincipalKind PrincipalKind { get; set; }

    public Guid PrincipalId { get; set; }
}

public interface IHelpDeskProjectAccessAppService : IApplicationService
{
    Task<List<HelpDeskProjectAccessGrantDto>> GetListAsync(Guid projectId);

    Task<HelpDeskProjectAccessGrantDto> GrantAsync(Guid projectId, GrantHelpDeskProjectAccessInput input);

    Task RevokeAsync(Guid projectId, Guid grantId);
}
