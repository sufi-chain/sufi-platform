using SufiChain.SufiPlatform.SufiAI.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

public class HooshvaresPageChromeTests
{
    [Fact]
    public void HooshvaresPage_Fa_ChromeLocalized()
    {
        var fa = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Domain.Shared/Localization/SufiAIHooshvare/fa.json");
        Assert.Contains("\"Create\": \"ایجاد\"", fa, StringComparison.Ordinal);
        Assert.Contains("\"Actions\": \"عملیات\"", fa, StringComparison.Ordinal);
        Assert.Contains("\"Status\": \"وضعیت\"", fa, StringComparison.Ordinal);
        Assert.Contains("\"Refresh\": \"بازخوانی\"", fa, StringComparison.Ordinal);
        Assert.Contains("گفت‌وگو", fa, StringComparison.Ordinal);

        var razor = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvaresPage.razor");
        Assert.Contains("L[\"Create\"]", razor, StringComparison.Ordinal);
        Assert.Contains("L[\"Actions\"]", razor, StringComparison.Ordinal);
        Assert.Contains("L[\"Status\"]", razor, StringComparison.Ordinal);
        Assert.DoesNotContain(">Create<", razor, StringComparison.Ordinal);
    }

    [Fact]
    public void WorkspaceCell_IsolatesNameAndProvider()
    {
        var razor = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvaresPage.razor");
        Assert.Contains("<bdi", razor, StringComparison.Ordinal);
        Assert.Contains("WorkspaceCellName", razor, StringComparison.Ordinal);
        Assert.Contains("WorkspaceCellProvider", razor, StringComparison.Ordinal);

        var provider = HooshvareWorkspaceCell.ProviderModel(
            "زیرساخت صوفی-ca55f438 (OpenRouter / openrouter/free)",
            null,
            null);
        Assert.Equal("OpenRouter / openrouter/free", provider);
    }

    [Fact]
    public void WorkspaceCell_HidesRawHashSuffix()
    {
        var name = HooshvareWorkspaceCell.DisplayName("زیرساخت صوفی-ca55f438 (OpenRouter / openrouter/free)");
        Assert.Equal("زیرساخت صوفی", name);
        Assert.DoesNotContain("ca55f438", name, StringComparison.Ordinal);

        var fromFields = HooshvareWorkspaceCell.ProviderModel("زیرساخت صوفی-ca55f438", "OpenRouter", "openrouter/free");
        Assert.Equal("OpenRouter / openrouter/free", fromFields);
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !(Directory.Exists(Path.Combine(dir.FullName, "modules")) &&
                 File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx"))))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar)));
    }
}
