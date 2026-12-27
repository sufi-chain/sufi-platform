namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;

/// <summary>
/// Generates per-tenant, concurrency-safe ticket display numbers (e.g. <c>HD-1</c>).
/// </summary>
public interface ITicketNumberGenerator
{
    Task<string> GenerateAsync(CancellationToken cancellationToken = default);

    Task<string> GenerateForProjectAsync(string projectKey, Guid projectId, CancellationToken cancellationToken = default);
}
