using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.ShortLinks;

public class ShortLinkCopyNoticeTests
{
    [Fact]
    public void Copying_a_short_link_uses_a_toast()
    {
        var page = File.ReadAllText(Path.Combine(
            FindRepoRoot(), "modules", "short-links", "src",
            "SufiChain.SufiPlatform.ShortLinks.Blazor", "Pages", "ShortLinks",
            "ShortLinkManagement.razor.cs"));
        var methodStart = page.IndexOf("Task CopyShortLinkAsync", StringComparison.Ordinal);
        methodStart.ShouldBeGreaterThanOrEqualTo(0);
        var method = page[methodStart..];
        method.ShouldContain("Notify.SuccessAsync(L[\"LinkCopiedToClipboard\"])");
        method.ShouldContain("Notify.WarnAsync(L[\"FailedToCopyLink\"])");
        method.ShouldNotContain("Message.SuccessAsync(L[\"LinkCopiedToClipboard\"])");
        method.ShouldNotContain("Message.WarnAsync");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("SufiChain.SufiPlatform.slnx");
    }
}
