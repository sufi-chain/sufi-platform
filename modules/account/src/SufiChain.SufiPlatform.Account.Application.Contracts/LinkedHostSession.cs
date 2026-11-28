using System;

namespace SufiChain.SufiPlatform.Account;

public static class LinkedHostSession
{
    public const string SourceUserIdClaim = "sufi_link_source_user";

    public const string SourceIsHostClaim = "sufi_link_source_is_host";

    public const string BackToHostPath = "/account/back-to-host";

    public static bool IsReturnToHostAvailable(string? sourceUserId, string? sourceIsHost) =>
        string.Equals(sourceIsHost, "true", StringComparison.Ordinal) &&
        Guid.TryParse(sourceUserId, out _);

    /// <summary>
    /// The host user may be signed in again only while the account is active,
    /// not locked out, and still linked to the workspace user.
    /// </summary>
    public static bool CanSignInAsHost(bool isActive, bool isLockedOut, bool linkExists) =>
        isActive && !isLockedOut && linkExists;
}
