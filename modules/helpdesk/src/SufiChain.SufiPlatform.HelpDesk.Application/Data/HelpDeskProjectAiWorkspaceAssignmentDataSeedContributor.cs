using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Data;

/// <summary>
/// Seeds default HelpDesk project AI workspace assignments after platform hooshvares are seeded.
/// </summary>
public class HelpDeskProjectAiWorkspaceAssignmentDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly IHelpDeskProjectAiWorkspaceAssignmentInitializer _assignmentInitializer;
    private readonly ICurrentTenant _currentTenant;

    public HelpDeskProjectAiWorkspaceAssignmentDataSeedContributor(
        IHelpDeskProjectRepository projectRepository,
        IHelpDeskProjectAiWorkspaceAssignmentInitializer assignmentInitializer,
        ICurrentTenant currentTenant)
    {
        _projectRepository = projectRepository;
        _assignmentInitializer = assignmentInitializer;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (_currentTenant.Change(context?.TenantId))
        {
            var projects = await _projectRepository.GetListAsync();
            foreach (var project in projects.Where(project => project.TenantId == context?.TenantId))
            {
                await _assignmentInitializer.EnsureDefaultAssignmentsAsync(project.Id, project.TenantId);
            }
        }
    }
}
