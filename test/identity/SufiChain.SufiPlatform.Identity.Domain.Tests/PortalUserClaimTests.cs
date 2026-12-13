using System.IO;
using Shouldly;
using Volo.Abp.Guids;
using Xunit;

namespace SufiChain.SufiPlatform.Identity;

public class PortalUserClaimTests
{
    [Fact]
    public void Tag_sets_the_portal_user_kind_claim()
    {
        var user = new IdentityUser(Guid.NewGuid(), "visitor", "visitor@example.com", tenantId: null);

        PortalUserClaims.Tag(user, SimpleGuidGenerator.Instance);

        var claim = user.Claims.ShouldHaveSingleItem();
        claim.ClaimType.ShouldBe(PortalUserClaimConsts.UserKindClaimType);
        claim.ClaimValue.ShouldBe(PortalUserClaimConsts.PortalValue);
        claim.ClaimType.ShouldBe("SufiSaas.UserKind");
        claim.ClaimValue.ShouldBe("portal");
    }

    [Fact]
    public void Tag_does_not_duplicate_an_existing_portal_claim()
    {
        var user = new IdentityUser(Guid.NewGuid(), "visitor", "visitor@example.com", tenantId: null);

        PortalUserClaims.Tag(user, SimpleGuidGenerator.Instance);
        PortalUserClaims.Tag(user, SimpleGuidGenerator.Instance);

        user.Claims.Count.ShouldBe(1);
    }

    [Fact]
    public void Portal_registration_flows_tag_the_new_user()
    {
        var root = FindRepoRoot();
        var registrations = new[]
        {
            Path.Combine(root, "modules/account/src/SufiChain.SufiPlatform.Account.Application/AccountAppService.cs"),
            Path.Combine(root, "modules/account/src/SufiChain.SufiPlatform.Account.Application/AccountOtpAppService.cs"),
            Path.Combine(root, "modules/crm/src/SufiChain.SufiPlatform.SufiCRM.Contacts.Application/Onboarding/ContactOnboardingBridgeAppService.cs")
        };

        foreach (var path in registrations)
        {
            File.ReadAllText(path).ShouldContain("PortalUserClaims.Tag");
        }

        var staffCreate = File.ReadAllText(Path.Combine(
            root,
            "modules/identity/src/SufiChain.SufiPlatform.Identity.Application/IdentityUserAppService.cs"));
        staffCreate.ShouldNotContain("PortalUserClaims.Tag");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return dir.FullName;
    }
}
