namespace SufiChain.SufiPlatform.UI.Abstractions.Account;

/// <summary>
/// One-time login completion. <see cref="TenantId"/> is null for the host.
/// The id is the circuit tenant at issue time. The complete-login GET does not
/// carry that tenant on its own.
/// </summary>
public readonly struct LoginCompletionToken
{
    public LoginCompletionToken(Guid userId, string? returnUrl, bool rememberMe, Guid? tenantId)
    {
        UserId = userId;
        ReturnUrl = returnUrl;
        RememberMe = rememberMe;
        TenantId = tenantId;
    }

    public Guid UserId { get; }

    public string? ReturnUrl { get; }

    public bool RememberMe { get; }

    public Guid? TenantId { get; }
}

/// <summary>
/// Stores a one-time token so that after successful login in an Interactive Server circuit,
/// the client can perform a full-page GET to an endpoint that consumes the token and sets the auth cookie.
/// </summary>
public interface ILoginCompletionTokenStore
{
    /// <summary>
    /// When true, the host has registered a real store and the token + complete-login flow is used.
    /// When false, the component should use HttpContext.Response.Redirect (e.g. static SSR or native POST).
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Creates a one-time token for the given user and return URL. Token should expire after a short time (e.g. 1 minute).
    /// The implementation stores the current tenant (null for the host) with the token.
    /// </summary>
    Task<string> CreateAsync(Guid userId, string? returnUrl, bool rememberMe = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Consumes the token and returns the user, return URL, remember-me flag, and tenant, or null if invalid/expired.
    /// Token is single-use.
    /// </summary>
    Task<LoginCompletionToken?> ConsumeAsync(string token, CancellationToken cancellationToken = default);
}
