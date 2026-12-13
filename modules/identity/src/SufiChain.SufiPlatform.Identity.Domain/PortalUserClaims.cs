using System.Security.Claims;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.Identity;

/// <summary>
/// Claim stamped on external portal, customer, and end-user accounts.
/// Hosted SaaS uses this claim to exclude those users from staff seat caps.
/// The values are local constants. This assembly does not reference a SaaS module.
/// </summary>
public static class PortalUserClaimConsts
{
    public const string UserKindClaimType = "SufiSaas.UserKind";

    public const string PortalValue = "portal";
}

/// <summary>Applies <see cref="PortalUserClaimConsts"/> to an identity user.</summary>
public static class PortalUserClaims
{
    public static void Tag(IdentityUser user, IGuidGenerator guidGenerator)
    {
        var claim = new Claim(PortalUserClaimConsts.UserKindClaimType, PortalUserClaimConsts.PortalValue);
        if (user.FindClaim(claim) != null)
        {
            return;
        }

        user.AddClaim(guidGenerator, claim);
    }
}
