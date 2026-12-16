using Shouldly;
using SufiChain.SufiPlatform.Identity;
using Xunit;

namespace SufiChain.SufiPlatform.Account;

public class Acc27LinkedAccountsTests
{
    [Fact]
    public void Host_user_sees_the_other_side_when_they_are_the_source()
    {
        var hostId = Guid.NewGuid();
        var tenantUserId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var link = new IdentityLinkUser(Guid.NewGuid(), hostId, null, tenantUserId, tenantId);

        var other = IdentityLinkUserAppService.PeekOtherSide(link, new IdentityLinkUserInfo(hostId, null));

        other.UserId.ShouldBe(tenantUserId);
        other.TenantId.ShouldBe(tenantId);
    }

    [Fact]
    public void Host_user_sees_the_other_side_when_they_are_the_target()
    {
        var hostId = Guid.NewGuid();
        var tenantUserId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var link = new IdentityLinkUser(Guid.NewGuid(), tenantUserId, tenantId, hostId, null);

        var other = IdentityLinkUserAppService.PeekOtherSide(link, new IdentityLinkUserInfo(hostId, null));

        other.UserId.ShouldBe(tenantUserId);
        other.TenantId.ShouldBe(tenantId);
    }

    [Fact]
    public void SameTenant_treats_null_and_empty_as_host()
    {
        IdentityLinkUserAppService.SameTenant(null, Guid.Empty).ShouldBeTrue();
        IdentityLinkUserAppService.SameTenant(Guid.NewGuid(), null).ShouldBeFalse();
    }

    [Fact]
    public void Unlink_asks_for_confirm_and_shows_success()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(),
            "modules/account/src/SufiChain.SufiPlatform.Account.Blazor/Components/Profile/LinkedAccountsSettings.razor.cs"));
        source.ShouldContain("Message.ConfirmAsync");
        source.ShouldContain("UnlinkAccountConfirm");
        source.ShouldContain("UnlinkAccountSuccess");
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}
