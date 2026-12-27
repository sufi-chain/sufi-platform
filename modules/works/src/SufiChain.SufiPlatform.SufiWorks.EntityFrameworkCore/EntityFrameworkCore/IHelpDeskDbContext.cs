using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.EntityFrameworkCore;

[ConnectionStringName(SufiWorksDbProperties.ConnectionStringName)]
public interface IHelpDeskDbContext : IEfCoreDbContext
{
    DbSet<HelpDeskProject> HelpDeskProjects { get; }
    DbSet<ProjectAiWorkspaceAssignment> ProjectAiWorkspaceAssignments { get; }
    DbSet<HelpDeskProjectAccessGrant> ProjectAccessGrants { get; }
}
