using Shouldly;
using SufiChain.SufiPlatform.Data;
using Xunit;

namespace SufiChain.SufiPlatform.Data.Tests;

public class BusinessLocalizationTests
{
    [Theory]
    [InlineData("Structure:docs:DisplayName", true)]
    [InlineData("Hooshvare:coach:DisplayName", true)]
    [InlineData("MCPTool:calendar.search:DisplayName", true)]
    [InlineData("SeededMenu:main:DisplayName", true)]
    [InlineData("Plan:pro:DisplayName", true)]
    [InlineData("Home", false)]
    [InlineData("", false)]
    public void Recognizes_business_localization_keys(string value, bool expected)
    {
        BusinessLocalizationHelper.IsBusinessLocalizationKey(value).ShouldBe(expected);
    }

    [Fact]
    public void Literal_labels_are_stored_and_rendered_as_typed()
    {
        BusinessTextEditorStorage.StoreLiteral("  خانه  ").ShouldBe("خانه");
        BusinessTextEditorStorage.ResolveDisplayName("خانه", "Home", "ignored").ShouldBe("خانه");
    }

    [Fact]
    public void Unresolved_business_keys_fall_back_to_the_plain_name()
    {
        var key = BusinessLocalizationKeys.SeededMenuDisplayName("main");

        BusinessTextEditorStorage.ResolveDisplayName(key, "Home", key).ShouldBe("Home");
        BusinessTextEditorStorage.ResolveDisplayName("_localizationKey", "Home", "خانه").ShouldBe("Home");
        BusinessTextEditorStorage.ResolveDisplayName(key, "Home", "خانه").ShouldBe("خانه");
    }

    [Fact]
    public void MultiCultureText_seeds_the_product_cultures()
    {
        var texts = MultiCultureText.Create("خانه", "Home", "الرئيسية", "Inicio");

        texts["fa"].ShouldBe("خانه");
        texts["en"].ShouldBe("Home");
        texts["ar"].ShouldBe("الرئيسية");
        texts["es"].ShouldBe("Inicio");
    }
}
