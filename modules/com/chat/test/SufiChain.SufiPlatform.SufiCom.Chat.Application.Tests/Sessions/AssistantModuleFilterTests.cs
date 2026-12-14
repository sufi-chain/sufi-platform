using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Data;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public class AssistantModuleFilterTests
{
    [Fact]
    public void A_raw_title_matches_its_module_prefix()
    {
        AssistantSessionProperties.MatchesModule(null, "SufiCMS:Writer", "SufiCMS").ShouldBeTrue();
        AssistantSessionProperties.MatchesModule(null, "SufiCMS:Writer", "SufiForms").ShouldBeFalse();
        AssistantSessionProperties.MatchesModule(null, "Direct chat", "SufiCMS").ShouldBeFalse();
    }

    [Fact]
    public void An_extra_property_key_matches_when_the_title_is_a_page_name()
    {
        var extra = new ExtraPropertyDictionary
        {
            [AssistantSessionProperties.HooshvareKey] = "SufiHelpDesk:KbDraft"
        };

        AssistantSessionProperties.MatchesModule(extra, "About us", "SufiHelpDesk").ShouldBeTrue();
        AssistantSessionProperties.MatchesModule(extra, "About us", "SufiCRM").ShouldBeFalse();
    }

    [Fact]
    public void Forms_and_crm_prefixes_stay_distinct()
    {
        var forms = new ExtraPropertyDictionary
        {
            [AssistantSessionProperties.HooshvareKey] = "SufiForms:FormCreator"
        };
        var crm = new ExtraPropertyDictionary
        {
            [AssistantSessionProperties.HooshvareKey] = "SufiCRM:Onboarding"
        };

        AssistantSessionProperties.MatchesModule(forms, null, "SufiForms").ShouldBeTrue();
        AssistantSessionProperties.MatchesModule(crm, null, "SufiForms").ShouldBeFalse();
        AssistantSessionProperties.MatchesModule(crm, null, "SufiCRM").ShouldBeTrue();
        AssistantSessionProperties.MatchesModule(forms, null, null).ShouldBeTrue();
    }
}
