using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding.Tests;

public class ContactLocationLabelTests
{
    [Fact]
    public void Map_pick_without_a_place_name_uses_the_coordinates()
    {
        ContactLocationLabel.FromPick(null, 35.7219, 51.3347)
            .ShouldBe("35.7219, 51.3347");
        ContactLocationLabel.FromPick("  ", 1, 2).ShouldBe("1, 2");
    }

    [Fact]
    public void An_existing_label_is_kept()
    {
        ContactLocationLabel.FromPick("  Office  ", 1, 2).ShouldBe("Office");
    }
}
