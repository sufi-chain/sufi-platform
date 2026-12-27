using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

public class LiveChatEmbedBindingTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public void CrossTenantToken_IsRejected_NoSessionNoContactNoTenantSwitch()
    {
        LiveChatEmbedBinding.Reject(
            TenantB,
            TenantA,
            "https://tenant-a.example",
            "https://console.example",
            ["https://tenant-a.example"],
            ["https://tenant-a.example"],
            requestHostIsConsoleOrTenant: true)
            .ShouldBe(LiveChatEmbedBinding.CrossTenant);
    }

    [Fact]
    public void SiteMismatch_IsRejected()
    {
        LiveChatEmbedBinding.Reject(
            TenantA,
            TenantA,
            "https://other.example",
            "https://console.example",
            ["https://sufichain.example"],
            ["https://tenant-a.example"],
            requestHostIsConsoleOrTenant: false)
            .ShouldBe(LiveChatEmbedBinding.SiteMismatch);
    }

    [Fact]
    public void MatchingSite_IsAccepted_ReachesAiPath()
    {
        LiveChatEmbedBinding.Reject(
            TenantA,
            TenantA,
            "https://sufichain.example",
            "https://console.example",
            ["https://sufichain.example"],
            null,
            requestHostIsConsoleOrTenant: false)
            .ShouldBeNull();
    }

    [Fact]
    public void ConsoleDirectPage_IsAccepted()
    {
        LiveChatEmbedBinding.Reject(
            null,
            TenantA,
            embeddingOrigin: null,
            "https://console.example",
            ["https://sufichain.example"],
            null,
            requestHostIsConsoleOrTenant: true)
            .ShouldBeNull();
    }

    [Fact]
    public void TenantPublicHost_And_CustomDomain_AreAccepted()
    {
        LiveChatEmbedBinding.Reject(
            TenantA,
            TenantA,
            "https://custom.example",
            "https://console.example",
            null,
            ["https://custom.example"],
            requestHostIsConsoleOrTenant: false)
            .ShouldBeNull();
    }
}
