using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Blazor.Tests;

public class SettingsSectionLinkTests
{
    [Fact]
    public void Section_links_keep_the_tab_and_drop_a_replaced_section()
    {
        SettingsSectionLink.For("communications", "sms")
            .ShouldBe("/panel/admin/settings?section=communications&tab=sms");

        var redirected = SettingsSectionLink.Redirect(
            "https://localhost/panel/admin/communications/providers/email-config?culture=fa&section=old&tab=voice&returnUrl=%2Fpanel",
            "communications",
            "email");

        redirected.ShouldBe("/panel/admin/settings?section=communications&tab=email&culture=fa&returnUrl=%2Fpanel");
        SettingsSectionLink.ReadTab("https://localhost/panel/admin/settings?section=communications&tab=voice")
            .ShouldBe("voice");
    }

    [Fact]
    public void Retired_suficom_section_opens_the_communications_retention_tab()
    {
        RetiredSettingsSections.Redirect("https://localhost/panel/admin/settings?section=email")
            .ShouldBeNull();

        RetiredSettingsSections.Redirect(
                "https://localhost/panel/admin/settings?section=suficom&culture=fa&returnUrl=%2Fpanel")
            .ShouldBe("/panel/admin/settings?section=communications&tab=retention&culture=fa&returnUrl=%2Fpanel");

        RetiredSettingsSections.Redirect(
                "https://localhost/panel/admin/settings?section=file-archiving&culture=fa")
            .ShouldBe("/panel/admin/settings?section=file-manager&tab=archive&culture=fa");
    }
}
