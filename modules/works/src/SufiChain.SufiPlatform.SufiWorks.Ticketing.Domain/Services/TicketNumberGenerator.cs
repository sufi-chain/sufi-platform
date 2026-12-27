using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;

public class TicketNumberGenerator : DomainService, ITicketNumberGenerator
{
    private readonly ITicketNumberSequenceRepository _sequenceRepository;
    private readonly IProjectTicketNumberSequenceRepository _projectSequenceRepository;

    protected ISettingProvider SettingProvider => LazyServiceProvider.LazyGetRequiredService<ISettingProvider>();

    public TicketNumberGenerator(
        ITicketNumberSequenceRepository sequenceRepository,
        IProjectTicketNumberSequenceRepository projectSequenceRepository)
    {
        _sequenceRepository = sequenceRepository;
        _projectSequenceRepository = projectSequenceRepository;
    }

    public virtual async Task<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var prefix = await SettingProvider.GetOrNullAsync(HelpDeskSettings.TicketNumberPrefix)
            ?? TicketingConsts.DefaultTicketNumberPrefix;

        var startString = await SettingProvider.GetOrNullAsync(HelpDeskSettings.TicketNumberSequenceStart);
        long startValue = long.TryParse(startString, out var parsed) && parsed > 0
            ? parsed
            : TicketingConsts.DefaultTicketNumberSequenceStart;

        var next = await _sequenceRepository.GetNextNumberAsync(CurrentTenant.Id, startValue, cancellationToken);
        return $"{prefix}{next}";
    }

    public virtual async Task<string> GenerateForProjectAsync(
        string projectKey,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var key = HelpDeskProjectKeyNormalizer.Normalize(projectKey);
        var next = await _projectSequenceRepository.GetNextNumberAsync(CurrentTenant.Id, projectId, cancellationToken);
        return $"{key}-{next}";
    }
}
