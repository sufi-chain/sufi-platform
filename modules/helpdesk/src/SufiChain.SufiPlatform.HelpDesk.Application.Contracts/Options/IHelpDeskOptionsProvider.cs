namespace SufiChain.SufiPlatform.HelpDesk.Options;

/// <summary>
/// Loads HelpDesk tenant settings into <see cref="HelpDeskOptions"/>.
/// </summary>
public interface IHelpDeskOptionsProvider
{
    Task<HelpDeskOptions> GetAsync(CancellationToken cancellationToken = default);
}
