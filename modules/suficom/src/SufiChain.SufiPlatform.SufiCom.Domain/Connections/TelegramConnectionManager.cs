using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Domain service for creating <see cref="TelegramConnection"/> aggregates and enforcing
/// the single-default-outbound invariant per tenant.
/// </summary>
public class TelegramConnectionManager : DomainService
{
    protected ITelegramConnectionRepository Repository { get; }

    public TelegramConnectionManager(ITelegramConnectionRepository repository)
    {
        Repository = repository;
    }

    public virtual async Task<TelegramConnection> CreateAsync(
        string phoneNumber,
        string displayName,
        string roleLabel,
        bool isEnabled = true,
        bool isDefaultOutbound = false,
        CancellationToken cancellationToken = default)
    {
        var connection = new TelegramConnection(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            phoneNumber,
            displayName,
            roleLabel,
            isEnabled,
            isDefaultOutbound);

        if (isDefaultOutbound)
        {
            await ClearOtherDefaultsAsync(connection.Id, cancellationToken);
        }

        return connection;
    }

    /// <summary>
    /// Marks <paramref name="connection"/> as the default outbound and clears the flag on any
    /// other connection in the same tenant so that at most one default exists.
    /// </summary>
    public virtual async Task SetDefaultOutboundAsync(
        TelegramConnection connection,
        CancellationToken cancellationToken = default)
    {
        connection.SetDefaultOutbound(true);
        await ClearOtherDefaultsAsync(connection.Id, cancellationToken);
    }

    protected virtual async Task ClearOtherDefaultsAsync(Guid keepConnectionId, CancellationToken cancellationToken)
    {
        var existing = await Repository.GetDefaultOutboundAsync(CurrentTenant.Id, cancellationToken);
        if (existing != null && existing.Id != keepConnectionId)
        {
            existing.SetDefaultOutbound(false);
            await Repository.UpdateAsync(existing, cancellationToken: cancellationToken);
        }
    }
}
