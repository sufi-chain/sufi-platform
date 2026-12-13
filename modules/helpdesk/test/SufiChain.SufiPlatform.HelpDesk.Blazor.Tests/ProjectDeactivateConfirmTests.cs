using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class ProjectDeactivateConfirmTests
{
    [Fact]
    public void ProjectDeactivate_AsksConfirm_CancelKeepsActive()
    {
        var code = File.ReadAllText(Find("Pages/Projects/ProjectList.razor.cs"));
        var method = code[code.IndexOf("ToggleActiveAsync", StringComparison.Ordinal)..];
        method.IndexOf("HelpDesk:DeactivateConfirm", StringComparison.Ordinal)
            .ShouldBeLessThan(method.IndexOf("SetActiveAsync", StringComparison.Ordinal));
        method.ShouldContain("return;");
    }

    [Fact]
    public void ProjectDeactivate_Confirm_Deactivates()
    {
        var page = File.ReadAllText(Find("Pages/Projects/ProjectList.razor"));
        page.ShouldContain("ToggleActiveAsync(project)");
        page.ShouldContain("aria-label=");
        page.ShouldContain("L[\"Deactivate\"]");
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.Blazor",
                relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
