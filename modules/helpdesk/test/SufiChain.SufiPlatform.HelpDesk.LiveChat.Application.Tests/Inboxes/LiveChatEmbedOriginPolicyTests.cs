using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public class LiveChatEmbedOriginPolicyTests
{
    private const string Host = "https://console.example";
    private const string Partner = "https://partner.example";
    private const string Other = "https://evil.example";

    [Fact]
    public void Allowed_origin_is_accepted_and_added_to_frame_ancestors()
    {
        var allowed = new[] { Partner };

        LiveChatEmbedOriginPolicy.IsCallerAllowed(allowed, Partner, Host).ShouldBeTrue();
        LiveChatEmbedOriginPolicy.BuildFrameAncestorsDirective(allowed)
            .ShouldBe("frame-ancestors 'self' https://partner.example");
    }

    [Fact]
    public void Another_origin_is_blocked_and_omitted_from_frame_ancestors()
    {
        var allowed = new[] { Partner };

        LiveChatEmbedOriginPolicy.IsCallerAllowed(allowed, Other, Host).ShouldBeFalse();
        LiveChatEmbedOriginPolicy.BuildFrameAncestorsDirective(allowed)
            .ShouldNotContain(Other);
    }

    [Fact]
    public void Empty_list_allows_only_the_host()
    {
        IReadOnlyList<string> empty = Array.Empty<string>();

        LiveChatEmbedOriginPolicy.IsCallerAllowed(empty, Host, Host).ShouldBeTrue();
        LiveChatEmbedOriginPolicy.IsCallerAllowed(empty, null, Host).ShouldBeTrue();
        LiveChatEmbedOriginPolicy.IsCallerAllowed(empty, Other, Host).ShouldBeFalse();
        LiveChatEmbedOriginPolicy.IsCallerAllowed(empty, "null", Host).ShouldBeFalse();
        LiveChatEmbedOriginPolicy.IsCallerAllowed(null, Other, Host).ShouldBeFalse();
        LiveChatEmbedOriginPolicy.BuildFrameAncestorsDirective(empty)
            .ShouldBe("frame-ancestors 'self'");
        LiveChatEmbedOriginPolicy.BuildFrameAncestorsDirective(null)
            .ShouldBe("frame-ancestors 'self'");
    }

    [Fact]
    public void Unsafe_origin_values_are_dropped_from_the_directive()
    {
        var allowed = new[]
        {
            Partner,
            "https://evil.example; frame-ancestors *",
            "javascript:alert(1)",
            "https://user:pass@evil.example"
        };

        var directive = LiveChatEmbedOriginPolicy.BuildFrameAncestorsDirective(allowed);

        directive.ShouldBe("frame-ancestors 'self' https://partner.example");
        directive.ShouldNotContain(";");
        directive.ShouldNotContain("*");
    }

    [Fact]
    public void Public_host_urls_and_hosts_become_exact_origins()
    {
        LiveChatEmbedOriginPolicy.ToFrameAncestorOrigin("https://public.offline.test:18443/support/chat")
            .ShouldBe("https://public.offline.test:18443");
        LiveChatEmbedOriginPolicy.ToFrameAncestorOrigin("tenant.example", "https://sufichain.com")
            .ShouldBe("https://tenant.example");
        LiveChatEmbedOriginPolicy.ToFrameAncestorOrigin("*", "https://sufichain.com").ShouldBeNull();
        LiveChatEmbedOriginPolicy.ToFrameAncestorOrigin("https://*.x.com").ShouldBeNull();
        LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin("https://*.x.com").ShouldBeNull();
        LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin("https://evil.example").ShouldBe("https://evil.example");
        LiveChatEmbedOriginPolicy.ToFrameAncestorOrigin("https://evil.example; frame-ancestors *").ShouldBeNull();
    }

    [Fact]
    public void Merge_replaces_an_existing_frame_ancestors_directive()
    {
        var merged = LiveChatEmbedOriginPolicy.MergeFrameAncestors(
            "default-src 'self'; frame-ancestors *",
            "frame-ancestors 'self'");

        merged.ShouldBe("default-src 'self'; frame-ancestors 'self'");
    }
}
