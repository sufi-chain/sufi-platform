using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class ChannelsFirstRenderLoadTests
{
    [Fact]
    public void Channels_page_loads_in_OnInitializedAsync_not_firstRender_only()
    {
        var source = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCom.Blazor", "Pages", "Admin", "Channels.razor.cs"));
        source.ShouldContain("OnInitializedAsync");
        source.ShouldContain("EnsureLoadedAsync");
        source.ShouldNotContain("if (firstRender)");
        source.ShouldNotContain("override async Task OnAfterRenderAsync");
    }

    private static string FindRepoFile(params string[] parts)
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
