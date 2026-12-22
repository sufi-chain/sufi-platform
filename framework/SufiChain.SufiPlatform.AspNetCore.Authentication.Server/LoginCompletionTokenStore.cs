using Microsoft.Extensions.Caching.Memory;
using SufiChain.SufiPlatform.UI.Abstractions.Account;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.AspNetCore.Authentication.Server;

/// <summary>
/// Default IMemoryCache-based one-time token store for login completion.
/// Used so the Blazor Interactive Server circuit can redirect to a GET endpoint
/// that sets the auth cookie in a normal HTTP request.
/// Registered by <see cref="SufiAuthenticationServerModule"/>.
/// The tenant id is copied from <see cref="ICurrentTenantAccessor"/> when the token is issued.
/// </summary>
public class LoginCompletionTokenStore : ILoginCompletionTokenStore
{
    private const string CacheKeyPrefix = "LoginCompletion:";
    private static readonly TimeSpan TokenExpiry = TimeSpan.FromMinutes(1);
    private readonly IMemoryCache _cache;
    private readonly ICurrentTenantAccessor _currentTenantAccessor;
    private readonly TimeProvider _time;
    private readonly object _gate = new();

    public bool IsSupported => true;

    public LoginCompletionTokenStore(IMemoryCache cache, ICurrentTenantAccessor currentTenantAccessor)
        : this(cache, currentTenantAccessor, TimeProvider.System)
    {
    }

    public LoginCompletionTokenStore(
        IMemoryCache cache,
        ICurrentTenantAccessor currentTenantAccessor,
        TimeProvider time)
    {
        _cache = cache;
        _currentTenantAccessor = currentTenantAccessor;
        _time = time;
    }

    public Task<string> CreateAsync(Guid userId, string? returnUrl, bool rememberMe = false, CancellationToken cancellationToken = default)
    {
        var token = Guid.NewGuid().ToString("N");
        var now = _time.GetUtcNow();
        var entry = new LoginCompletionEntry(
            userId,
            returnUrl,
            rememberMe,
            _currentTenantAccessor.Current?.TenantId,
            now.Add(TokenExpiry));
        _cache.Set(CacheKeyPrefix + token, entry, TokenExpiry);
        return Task.FromResult(token);
    }

    public Task<LoginCompletionToken?> ConsumeAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Task.FromResult<LoginCompletionToken?>(null);
        }

        var key = CacheKeyPrefix + token.Trim();
        LoginCompletionEntry? entry;
        lock (_gate)
        {
            try
            {
                if (!_cache.TryGetValue(key, out entry) || entry == null)
                {
                    return Task.FromResult<LoginCompletionToken?>(null);
                }
            }
            catch (InvalidCastException)
            {
                _cache.Remove(key);
                return Task.FromResult<LoginCompletionToken?>(null);
            }

            _cache.Remove(key);
        }

        if (entry.ExpiresAt <= _time.GetUtcNow())
        {
            return Task.FromResult<LoginCompletionToken?>(null);
        }

        return Task.FromResult<LoginCompletionToken?>(new LoginCompletionToken(
            entry.UserId,
            entry.ReturnUrl,
            entry.RememberMe,
            entry.TenantId));
    }

    private sealed record LoginCompletionEntry(
        Guid UserId,
        string? ReturnUrl,
        bool RememberMe,
        Guid? TenantId,
        DateTimeOffset ExpiresAt);
}
