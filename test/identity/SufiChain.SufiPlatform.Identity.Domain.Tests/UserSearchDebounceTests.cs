using SufiChain.SufiPlatform.Identity;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Identity.Domain.Tests;

public class UserSearchDebounceTests
{
    [Fact]
    public void Typing_Waits()
    {
        UserSearchDebounce.ApplyImmediately(null, "ali").ShouldBeFalse();
        UserSearchDebounce.DelayMs.ShouldBe(300);
    }

    [Fact]
    public void Enter_AndClear_ApplyAtOnce()
    {
        UserSearchDebounce.ApplyImmediately("Enter", "ali").ShouldBeTrue();
        File.ReadAllText(FindPage()).ShouldContain("RefreshFromFirstPageAsync");
        UserSearchDebounce.ApplyImmediately(null, "").ShouldBeTrue();
        UserSearchDebounce.ApplyImmediately(null, null).ShouldBeTrue();
    }

    private static string FindPage()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules/identity/src/SufiChain.SufiPlatform.Identity.Blazor/Pages/UserManagement.razor.cs");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("UserManagement.razor.cs");
    }
}
