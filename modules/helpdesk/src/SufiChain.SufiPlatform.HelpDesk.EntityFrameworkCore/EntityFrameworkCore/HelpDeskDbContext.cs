using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.HelpDesk.EntityFrameworkCore;

[ConnectionStringName(SufiHelpDeskDbProperties.ConnectionStringName)]
public class HelpDeskDbContext : AbpDbContext<HelpDeskDbContext>, IHelpDeskDbContext
{
    public DbSet<HelpDeskProject> HelpDeskProjects { get; set; } = null!;
    public DbSet<ProjectAiWorkspaceAssignment> ProjectAiWorkspaceAssignments { get; set; } = null!;
    public DbSet<HelpDeskProjectAccessGrant> ProjectAccessGrants { get; set; } = null!;

    public HelpDeskDbContext(DbContextOptions<HelpDeskDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureHelpDesk();
    }
}
