using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// #531: builds the playground session list from the user's session states. A state whose chat session the current
/// user does not own (<see cref="AbpAuthorizationException"/>) or that no longer exists
/// (<see cref="EntityNotFoundException"/>) is skipped, so the rest of the list still loads. Any other error propagates.
/// The single-session ownership check is not changed: callers that open one session call the owned-session getter
/// directly and are still denied.
/// </summary>
public static class HooshvarePlaygroundOwnedSessionList
{
    public static async Task<List<TSession>> CollectAsync<TSession>(
        IEnumerable<Guid> sessionIds,
        int maxResultCount,
        Func<Guid, Task<TSession>> getOwnedSessionAsync,
        Action<Guid, Exception>? onSkipped = null)
    {
        var result = new List<TSession>();
        if (maxResultCount <= 0)
        {
            return result;
        }

        foreach (var sessionId in sessionIds)
        {
            try
            {
                result.Add(await getOwnedSessionAsync(sessionId));
            }
            catch (Exception exception) when (exception is AbpAuthorizationException or EntityNotFoundException)
            {
                onSkipped?.Invoke(sessionId, exception);
                continue;
            }

            if (result.Count >= maxResultCount)
            {
                break;
            }
        }

        return result;
    }
}