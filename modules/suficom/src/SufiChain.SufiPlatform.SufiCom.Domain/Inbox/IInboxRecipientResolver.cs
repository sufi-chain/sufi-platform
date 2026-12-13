using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Resolves recipient user ids for broadcast notifications (ToAllUsers).
/// Hosts should provide an implementation backed by their identity store;
/// the default implementation returns an empty list.
/// </summary>
public interface IInboxRecipientResolver
{
    /// <summary>
    /// Returns all user ids of the given tenant that should receive broadcast notifications.
    /// </summary>
    Task<List<Guid>> GetAllUserIdsAsync(Guid? tenantId);
}
