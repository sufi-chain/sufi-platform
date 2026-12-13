using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.EntityFrameworkCore;

[ConnectionStringName(SufiHelpDeskDbProperties.ConnectionStringName)]
public interface IHelpDeskDbContext : IEfCoreDbContext
{
    DbSet<HelpDeskProject> HelpDeskProjects { get; }
    DbSet<ProjectAiWorkspaceAssignment> ProjectAiWorkspaceAssignments { get; }
    DbSet<HelpDeskProjectAccessGrant> ProjectAccessGrants { get; }
}
