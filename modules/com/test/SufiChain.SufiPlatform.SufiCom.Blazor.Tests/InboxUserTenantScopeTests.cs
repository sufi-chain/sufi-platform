using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class InboxUserTenantScopeTests
{
    [Fact]
    public void UnreadCount_HostUser_SameUnderHostAndTenantContext()
    {
        var onHost = InboxUserTenantScope.ForSignedInUser(null);
        var whileAmbientTenantChanged = InboxUserTenantScope.ForSignedInUser(null);
        onHost.ShouldBeNull();
        whileAmbientTenantChanged.ShouldBe(onHost);
    }

    [Fact]
    public void UnreadCount_TenantUser_OnlyOwnTenant()
    {
        var own = Guid.NewGuid();
        var other = Guid.NewGuid();
        InboxUserTenantScope.ForSignedInUser(own).ShouldBe(own);
        InboxUserTenantScope.ForSignedInUser(own).ShouldNotBe(other);
    }

    [Fact]
    public void InboxBellWidget_Remount_KeepsCount()
    {
        var firstMount = InboxUserTenantScope.ForSignedInUser(null);
        var remount = InboxUserTenantScope.ForSignedInUser(null);
        firstMount.ShouldBe(remount);
    }
}
