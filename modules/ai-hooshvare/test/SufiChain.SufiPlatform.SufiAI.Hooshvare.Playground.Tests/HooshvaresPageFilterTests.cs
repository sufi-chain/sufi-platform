namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

public class HooshvaresPageFilterTests
{
    [Fact]
    public void HooshvaresPage_FilterByLocalizedName_MatchesShownRows()
    {
        var razor = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvaresPage.razor");
        Assert.Contains("ValueFunc=\"@(item => ResolveGridDisplayName(item))\"", razor, StringComparison.Ordinal);

        var column = Read("independent-projects/sufi-blazor/src/SufiChain.SufiBlazor/Components/Data/SbColumn.razor");
        Assert.Contains("if (ValueFunc != null)", column, StringComparison.Ordinal);

        var grid = Read("independent-projects/sufi-blazor/src/SufiChain.SufiBlazor/Components/Data/SbDataGrid.razor");
        var filter = grid.IndexOf("private bool MatchesFilter", StringComparison.Ordinal);
        Assert.True(filter > 0);
        Assert.Contains("column.GetValue(item)", grid.Substring(filter, 400), StringComparison.Ordinal);
    }

    [Fact]
    public void HooshvaresPage_FilterByRawKey_NoLongerMatches()
    {
        var razor = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvaresPage.razor");
        var column = razor.IndexOf("<SbColumn TItem=\"HooshvareDefinitionListDto\" Field=\"DisplayName\"", StringComparison.Ordinal);
        Assert.True(column > 0);
        var slice = razor.Substring(column, Math.Min(500, razor.Length - column));
        Assert.Contains("ValueFunc", slice, StringComparison.Ordinal);
        Assert.DoesNotContain("ValueFunc=\"@(item => item.DisplayName)\"", slice, StringComparison.Ordinal);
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
        var full = Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full) && relative.StartsWith("independent-projects/", StringComparison.Ordinal))
        {
            full = Path.Combine(dir.Parent!.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
        }

        return File.ReadAllText(full);
    }
}
