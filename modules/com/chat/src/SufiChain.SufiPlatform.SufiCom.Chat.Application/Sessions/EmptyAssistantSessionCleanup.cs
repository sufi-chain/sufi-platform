using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

/// <summary>
/// Closes open assistant sessions that still have no messages after the configured age.
/// Support, direct, group and email sessions are left alone. A dry run only counts.
/// </summary>
public class EmptyAssistantSessionCleanup : ITransientDependency
{
    public const int DefaultAgeMinutes = 60;

    private readonly IChatSessionRepository _sessions;
    private readonly IChatMessageRepository _messages;
    private readonly ChatSessionManager _sessionManager;
    private readonly ISettingProvider _settings;
    private readonly IClock _clock;
    private readonly ILogger<EmptyAssistantSessionCleanup> _logger;

    public EmptyAssistantSessionCleanup(
        IChatSessionRepository sessions,
        IChatMessageRepository messages,
        ChatSessionManager sessionManager,
        ISettingProvider settings,
        IClock clock,
        ILogger<EmptyAssistantSessionCleanup> logger)
    {
        _sessions = sessions;
        _messages = messages;
        _sessionManager = sessionManager;
        _settings = settings;
        _clock = clock;
        _logger = logger;
    }

    public virtual async Task<int> CloseCurrentAsync(bool dryRun, CancellationToken cancellationToken = default)
    {
        var minutes = await ReadAgeMinutesAsync();
        var cutoff = _clock.Now.AddMinutes(-minutes);
        var candidates = await _sessions.GetListAsync(
            session => session.ConversationKind == ConversationKind.Assistant
                && session.Status == ChatSessionStatus.Open
                && session.CreationTime <= cutoff,
            cancellationToken: cancellationToken);

        var closed = 0;
        foreach (var session in candidates)
        {
            if (!IsEmptyAssistant(session, cutoff))
            {
                continue;
            }

            long messageCount;
            try
            {
                messageCount = await _messages.GetCountBySessionAsync(session.Id, includeInternal: true, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Empty assistant session {SessionId} could not be counted.", session.Id);
                continue;
            }

            if (messageCount > 0)
            {
                continue;
            }

            closed++;
            if (dryRun)
            {
                continue;
            }

            try
            {
                await _sessionManager.CloseAsync(session);
            }
            catch (Exception ex)
            {
                closed--;
                _logger.LogWarning(ex, "Empty assistant session {SessionId} was not closed.", session.Id);
            }
        }

        _logger.LogInformation(
            "Empty assistant session cleanup {Mode} {Count} session(s) older than {Minutes} minutes.",
            dryRun ? "counted" : "closed",
            closed,
            minutes);
        return closed;
    }

    public static bool IsEmptyAssistant(ChatSession session, DateTime cutoff) =>
        session.ConversationKind == ConversationKind.Assistant
        && session.Status == ChatSessionStatus.Open
        && session.CreationTime <= cutoff;

    private async Task<int> ReadAgeMinutesAsync()
    {
        var raw = await _settings.GetOrNullAsync(ChatSettingNames.General.EmptyAssistantSessionMinutes);
        return int.TryParse(raw, out var minutes) && minutes > 0 ? minutes : DefaultAgeMinutes;
    }
}

public class EmptyAssistantSessionSweep : ITransientDependency
{
    private readonly EmptyAssistantSessionCleanup _cleanup;
    private readonly ICurrentTenant _currentTenant;
    private readonly ITenantRepository? _tenants;
    private readonly ILogger<EmptyAssistantSessionSweep> _logger;

    public EmptyAssistantSessionSweep(
        EmptyAssistantSessionCleanup cleanup,
        ICurrentTenant currentTenant,
        ILogger<EmptyAssistantSessionSweep> logger,
        IServiceProvider services)
    {
        _cleanup = cleanup;
        _currentTenant = currentTenant;
        _logger = logger;
        _tenants = services.GetService<ITenantRepository>();
    }

    public virtual async Task<int> SweepAsync(bool dryRun, CancellationToken cancellationToken = default)
    {
        var total = 0;
        using (_currentTenant.Change(null))
        {
            total += await _cleanup.CloseCurrentAsync(dryRun, cancellationToken);
        }

        if (_tenants == null)
        {
            return total;
        }

        var tenants = await _tenants.GetListAsync(includeDetails: false, cancellationToken: cancellationToken);
        foreach (var tenant in tenants)
        {
            using (_currentTenant.Change(tenant.Id))
            {
                try
                {
                    total += await _cleanup.CloseCurrentAsync(dryRun, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Empty assistant session cleanup failed for tenant {TenantId}.", tenant.Id);
                }
            }
        }

        return total;
    }
}
