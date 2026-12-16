using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Hooshvare;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Data;

/// <summary>
/// AGT-08: anonymous visitor AI may only call the four CRM onboarding tools.
/// </summary>
public class HelpDeskLiveChatHooshvareSeedContractTests
{
    [Fact]
    public void Visitor_support_seed_allowlists_only_crm_onboarding_tools()
    {
        var contributor = new HelpDeskLiveChatHooshvareDataSeedContributor(
            Substitute.For<IPlatformHooshvareDefinitionSeeder>(),
            new HooshvareLocalizedShortcutPromptsBuilder(Microsoft.Extensions.Options.Options.Create(new AbpLocalizationOptions())),
            Substitute.For<ILocalizationTextSeeder>());

        var snapshot = contributor.GetSnapshots().ShouldHaveSingleItem();
        snapshot.Definition.RuntimeOptions.UseMcpTools.ShouldBeTrue();
        snapshot.Definition.RuntimeOptions.AllowedMcpToolNames.ShouldBe(
            HelpDeskVisitorSupportHooshvareKeys.AnonymousMcpToolNames.ToList());
        snapshot.Definition.RuntimeOptions.AllowedMcpToolNames.ShouldNotContain("identity.search_users");
        snapshot.Definition.IsPublic.ShouldBeTrue();
    }
}
