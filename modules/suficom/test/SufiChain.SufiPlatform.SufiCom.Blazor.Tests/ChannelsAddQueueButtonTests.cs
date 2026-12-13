using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class ChannelsAddQueueButtonTests
{
    [Fact]
    public void Channels_AddQueueButton_DoesNotShrink()
    {
        var source = File.ReadAllText(Find(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "Channels.razor"));
        source.ShouldContain("Class=\"channels-add-queue\"");
        source.ShouldContain("Wrap=\"true\"");
        var css = File.ReadAllText(Find(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "Channels.razor.css"));
        css.ShouldContain("flex: 0 0 auto");
        css.ShouldContain("white-space: nowrap");
        css.ShouldContain("flex-wrap: wrap");
    }

    private static string Find(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var nested = Path.Combine(new[] { dir.FullName, "modules", "suficom" }.Concat(parts).ToArray());
            if (File.Exists(nested))
            {
                return nested;
            }

            var path = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
