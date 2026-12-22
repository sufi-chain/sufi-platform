using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.OpenIddict.MongoDB;

public static class SufiOpenIddictMongoDbContextExtensions
{
    public static void ConfigureSufiOpenIddict(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));
        builder.ConfigureOpenIddict();
    }
}
