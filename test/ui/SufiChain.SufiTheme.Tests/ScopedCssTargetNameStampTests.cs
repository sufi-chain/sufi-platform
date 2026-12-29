using Shouldly;
using Xunit;

namespace SufiChain.SufiTheme.Tests;

public class ScopedCssTargetNameStampTests
{
    [Fact]
    public void Platform_build_rewrites_scoped_css_when_TargetName_changes()
    {
        var targets = File.ReadAllText(ThemeCssFiles.Find("Directory.Build.targets"));

        targets.ShouldContain("SufiInvalidateScopedCssWhenTargetNameChanges");
        targets.ShouldContain("sufi-css-scope-targetname.txt");
        targets.ShouldContain("SufiVerifyScopedCssRewritesMatchComputedScopes");
        targets.ShouldContain("ComputeCssScope hashes TargetName");
        targets.ShouldContain("ScopedCssEnabled is often unset while Directory.Build.targets is evaluated");
    }
}
