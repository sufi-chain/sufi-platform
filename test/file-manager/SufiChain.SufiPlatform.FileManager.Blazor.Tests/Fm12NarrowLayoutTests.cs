using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.FileManager.Blazor;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Tests;

public class Fm12NarrowLayoutTests
{
    [Fact]
    public void English_stored_description_uses_seeded_key()
    {
        var key = FileStructureDescriptionResolve.KeyToLocalize(
            "cms-media",
            "Public images used by website pages and posts. Every upload or generated image is stored only after the user confirms it.");
        key.ShouldBe(BusinessLocalizationKeys.FileStructureDescription("cms-media"));
    }

    [Fact]
    public void Existing_business_key_is_kept()
    {
        var stored = BusinessLocalizationKeys.FileStructureDescription("cms-media");
        FileStructureDescriptionResolve.KeyToLocalize("cms-media", stored).ShouldBe(stored);
    }

}
