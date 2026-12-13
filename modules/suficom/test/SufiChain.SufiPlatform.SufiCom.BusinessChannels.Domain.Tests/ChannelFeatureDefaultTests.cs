using Shouldly;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiCom.Features;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom;

public class ChannelFeatureDefaultTests
{
    [Fact]
    public void Business_channels_default_off()
    {
        SufiComFeatures.Names.Channels.ShouldBe("SufiCom.Channels");
        var context = new FeatureDefinitionContext(new Volo.Abp.Features.FeatureDefinitionContext());
        new SufiComFeatureDefinitionProvider().Define(context);
        var feature = context.GetGroupOrNull(SufiComFeatures.GroupName)!
            .Features.Single(item => item.Name == SufiComFeatures.Names.Channels);
        feature.DefaultValue.ShouldBe("false");
    }
}
