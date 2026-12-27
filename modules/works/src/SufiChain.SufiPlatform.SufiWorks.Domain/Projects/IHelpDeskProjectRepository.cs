using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public interface IHelpDeskProjectRepository : IRepository<HelpDeskProject, Guid>
{
    Task<HelpDeskProject?> FindBySlugAsync(
        string slug,
        bool includeDetails = true,
        CancellationToken cancellationToken = default);

    Task<HelpDeskProject?> FindByKeyAsync(
        string key,
        bool includeDetails = true,
        CancellationToken cancellationToken = default);

    Task<HelpDeskProject?> FindByNameAsync(
        string name,
        bool includeDetails = true,
        CancellationToken cancellationToken = default);

    Task<List<HelpDeskProject>> GetActiveListAsync(
        CancellationToken cancellationToken = default);
}
