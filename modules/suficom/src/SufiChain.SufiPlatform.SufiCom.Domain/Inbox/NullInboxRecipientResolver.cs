using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Default recipient resolver that cannot resolve broadcast recipients.
/// Hosts should replace this with an identity-backed implementation
/// to support ToAllUsers notifications.
/// </summary>
[Dependency(TryRegister = true)]
public class NullInboxRecipientResolver : IInboxRecipientResolver, ITransientDependency
{
    public ILogger<NullInboxRecipientResolver> Logger { get; set; }

    public NullInboxRecipientResolver()
    {
        Logger = NullLogger<NullInboxRecipientResolver>.Instance;
    }

    public Task<List<Guid>> GetAllUserIdsAsync(Guid? tenantId)
    {
        Logger.LogWarning(
            "NullInboxRecipientResolver: cannot resolve broadcast recipients for tenant {TenantId}. " +
            "Register an IInboxRecipientResolver implementation to support ToAllUsers notifications.",
            tenantId);
        return Task.FromResult(new List<Guid>());
    }
}
