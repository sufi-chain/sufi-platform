namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public static class CmsDeliveryAccess
{
    /// <summary>
    /// A client-credentials token (authenticated, no user id) must carry the read or preview scope.
    /// Anonymous callers and signed-in users are always allowed, so the live console stays unchanged.
    /// </summary>
    public static bool DenyClient(bool isAuthenticated, bool hasUserId, IEnumerable<string>? scopes)
    {
        if (!isAuthenticated || hasUserId)
        {
            return false;
        }

        var granted = scopes ?? Enumerable.Empty<string>();
        return !granted.Contains(CmsDeliveryConsts.ReadScope, StringComparer.Ordinal)
            && !granted.Contains(CmsDeliveryConsts.PreviewScope, StringComparer.Ordinal);
    }

    public static IEnumerable<string> ReadScopes(IEnumerable<System.Security.Claims.Claim>? claims)
    {
        if (claims == null)
        {
            return Enumerable.Empty<string>();
        }

        return claims
            .Where(claim => claim.Type is "scope" or "oi_scp")
            .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
