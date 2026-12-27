using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Data;

/// <summary>
/// Seeds default HelpDesk project AI workspace assignments after platform hooshvares are seeded.
/// </summary>
public class HelpDeskProjectAiWorkspaceAssignmentDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly ICurrentTenant _currentTenant;

    public HelpDeskProjectAiWorkspaceAssignmentDataSeedContributor(
        IServiceProvider serviceProvider,
        IHelpDeskProjectRepository projectRepository,
        ICurrentTenant currentTenant)
    {
        _serviceProvider = serviceProvider;
        _projectRepository = projectRepository;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (_serviceProvider.GetService<IPlatformHooshvareResolver>() is null)
        {
            return;
        }

        var assignmentInitializer = _serviceProvider.GetService<IHelpDeskProjectAiWorkspaceAssignmentInitializer>();
        if (assignmentInitializer is null)
        {
            return;
        }

        using (_currentTenant.Change(context?.TenantId))
        {
            var projects = await _projectRepository.GetListAsync();
            foreach (var project in projects.Where(project => project.TenantId == context?.TenantId))
            {
                await assignmentInitializer.EnsureDefaultAssignmentsAsync(project.Id, project.TenantId);
            }
        }
    }
}
