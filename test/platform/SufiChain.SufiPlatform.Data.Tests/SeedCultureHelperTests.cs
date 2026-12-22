using Shouldly;
using SufiChain.SufiPlatform.Data;
using Volo.Abp.Data;
using Xunit;

namespace SufiChain.SufiPlatform.Data.Tests;

public class SeedCultureHelperTests
{
    [Fact]
    public void NormalizeCulture_keeps_the_primary_language()
    {
        SeedCultureHelper.NormalizeCulture(" fa-IR ").ShouldBe("fa");
        SeedCultureHelper.NormalizeCulture("EN_us").ShouldBe("en");
        SeedCultureHelper.NormalizeCulture(" ").ShouldBeNull();
    }

    [Fact]
    public void GetDefaultCulture_prefers_the_seed_context()
    {
        var context = new DataSeedContext();
        context.Properties[SufiConstants.DefaultCulturePropertyName] = "ar-SA";
        var options = new SufiDataSeedOptions { DefaultCulture = "fa" };

        SeedCultureHelper.GetDefaultCulture(context, options).ShouldBe("ar");
    }

    [Fact]
    public void GetSupportedCultures_falls_back_to_options_and_deduplicates()
    {
        var context = new DataSeedContext();
        context.Properties[SufiConstants.SupportedCulturesPropertyName] = new[] { "fa-IR", "FA", "en" };
        var options = new SufiDataSeedOptions();

        SeedCultureHelper.GetSupportedCultures(context, options).ShouldBe(["fa", "en"]);
        SeedCultureHelper.GetSupportedCultures(new DataSeedContext(), options)
            .ShouldBe(["fa", "en", "ar", "es"]);
    }
}
