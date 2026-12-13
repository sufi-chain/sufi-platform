using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

public class TicketIntakeContext
{
    public bool FeatureEnabled { get; init; }

    public HelpDeskProject? Project { get; init; }

    public TicketIntakeProfile? Profile { get; init; }

    public List<TicketIntakeOrganizationUnit> Units { get; init; } = new();

    public List<TicketIntakeCategory> Categories { get; init; } = new();

    public List<TicketIntakeFormBinding> Bindings { get; init; } = new();

    public bool IsRequired =>
        FeatureEnabled &&
        TicketIntakePlanner.IsRequired(Profile, Units, Categories, Bindings);
}

public class TicketIntakeCatalog : ITransientDependency
{
    private readonly IFeatureChecker _featureChecker;
    private readonly IRepository<HelpDeskProject, Guid> _projects;
    private readonly IRepository<TicketIntakeProfile, Guid> _profiles;
    private readonly IRepository<TicketIntakeCategory, Guid> _categories;
    private readonly IRepository<TicketIntakeFormBinding, Guid> _bindings;
    private readonly IOrganizationUnitRepository _organizationUnits;

    public TicketIntakeCatalog(
        IFeatureChecker featureChecker,
        IRepository<HelpDeskProject, Guid> projects,
        IRepository<TicketIntakeProfile, Guid> profiles,
        IRepository<TicketIntakeCategory, Guid> categories,
        IRepository<TicketIntakeFormBinding, Guid> bindings,
        IOrganizationUnitRepository organizationUnits)
    {
        _featureChecker = featureChecker;
        _projects = projects;
        _profiles = profiles;
        _categories = categories;
        _bindings = bindings;
        _organizationUnits = organizationUnits;
    }

    public virtual async Task<bool> FeatureEnabledAsync()
    {
        return await _featureChecker.IsEnabledAsync(HelpDeskFeatures.Names.Ticketing) &&
               await _featureChecker.IsEnabledAsync(HelpDeskFeatures.Names.TicketingDynamicIntake);
    }

    public virtual async Task<List<HelpDeskProject>> ListActiveAsync()
    {
        return await _projects.GetListAsync(project => project.IsActive);
    }

    public virtual async Task<TicketIntakeContext> LoadAsync(Guid projectId)
    {
        var featureEnabled = await FeatureEnabledAsync();
        var project = await _projects.FindAsync(projectId);
        var profile = await _profiles.FirstOrDefaultAsync(item => item.ProjectId == projectId);
        var categories = profile == null
            ? new List<TicketIntakeCategory>()
            : await _categories.GetListAsync(item => item.ProjectId == projectId);
        var bindings = profile == null
            ? new List<TicketIntakeFormBinding>()
            : await _bindings.GetListAsync(item => item.ProjectId == projectId);
        var storedUnits = await _organizationUnits.GetListAsync(includeDetails: false);
        var units = storedUnits
            .Select(unit => new TicketIntakeOrganizationUnit(unit.Id, unit.ParentId, unit.Code, unit.DisplayName))
            .ToList();

        return new TicketIntakeContext
        {
            FeatureEnabled = featureEnabled,
            Project = project,
            Profile = profile,
            Units = units,
            Categories = categories,
            Bindings = bindings
        };
    }
}
