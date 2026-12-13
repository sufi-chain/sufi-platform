using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class ProjectSettingsSectionsTests
{
    [Fact]
    public void Built_in_and_contributor_sections_use_the_agreed_ids_icons_and_orders()
    {
        var expected = new (string Id, string Icon, int Order, bool BuiltIn)[]
        {
            (ProjectSettingsSections.General, "settings", 10, true),
            (ProjectSettingsSections.PublicAccess, "globe", 20, true),
            (ProjectSettingsSections.Access, "users", 25, true),
            (ProjectSettingsSections.Languages, "file-text", 30, true),
            (ProjectSettingsSections.AiWorkspaces, "workspace", 40, true),
            (ProjectSettingsSections.Menu, "layout-sidebar-left", 50, false),
            (ProjectSettingsSections.LiveChatInboxes, "chat", 60, false),
            (ProjectSettingsSections.Ticketing, "life-buoy", 70, false)
        };

        ProjectSettingsSections.All.Select(section => (section.Id, section.Icon, section.Order, section.BuiltIn))
            .ShouldBe(expected);
        ProjectSettingsSections.All.Select(section => section.Order).Distinct().Count().ShouldBe(expected.Length);
        ProjectSettingsSections.All.Single(section => section.Id == ProjectSettingsSections.General).TitleKey
            .ShouldBe("HelpDesk:Section.General");
        ProjectSettingsSections.All.Single(section => section.Id == ProjectSettingsSections.General).EffectiveRailLabelKey
            .ShouldBe("HelpDesk:Section.General");
        ProjectSettingsSections.All.Single(section => section.Id == ProjectSettingsSections.AiWorkspaces).EffectiveRailLabelKey
            .ShouldBe("HelpDesk:Section.AiWorkspaces");
        ProjectSettingsSections.All.Single(section => section.Id == ProjectSettingsSections.LiveChatInboxes).TitleKey
            .ShouldBe("HelpDesk:Tab.LiveChatInboxes");
        ProjectSettingsSections.All.Single(section => section.Id == ProjectSettingsSections.Ticketing).TitleKey
            .ShouldBe("HelpDesk:Section.Ticketing");
    }

    [Theory]
    [InlineData("routes", "public-access")]
    [InlineData("ai", "ai-workspaces")]
    [InlineData("navigation", "menu")]
    [InlineData("categories", "menu")]
    [InlineData("ticketing-routing", "ticketing")]
    [InlineData("ticketing-priority", "ticketing")]
    [InlineData("ticketing-work-queues", "ticketing")]
    [InlineData("ticketing-sla", "ticketing")]
    [InlineData("ticketing-notifications", "ticketing")]
    [InlineData("ticketing-intake", "ticketing")]
    [InlineData("GENERAL", "general")]
    public void Legacy_tab_ids_map_to_canonical_section_ids(string requested, string expected)
    {
        ProjectSettingsSections.CanonicalId(requested).ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("unknown-tab")]
    public void Unknown_section_ids_are_not_rewritten(string? requested)
    {
        ProjectSettingsSections.CanonicalId(requested).ShouldBeNull();
    }

    [Fact]
    public void ApplyKnown_fills_icon_and_order_for_a_legacy_contributor_id()
    {
        var definition = new ProjectSettingsTabDefinition
        {
            Id = "navigation",
            TitleLocalizationKey = "KnowledgeBase:Menu"
        };

        ProjectSettingsSections.ApplyKnown(definition);

        definition.Id.ShouldBe(ProjectSettingsSections.Menu);
        definition.Icon.ShouldBe("layout-sidebar-left");
        definition.Order.ShouldBe(50);
        definition.TitleLocalizationKey.ShouldBe("KnowledgeBase:Menu");
    }

    [Fact]
    public void Duplicate_contributor_orders_are_shifted_off_built_in_orders()
    {
        var sections = new List<ProjectSettingsTabDefinition>
        {
            new() { Id = "menu", Order = 10 },
            new() { Id = "livechat-inboxes", Order = 10 },
            new() { Id = "ticketing", Order = 70 }
        };

        ProjectSettingsSections.EnsureUniqueOrders(sections).ShouldBeTrue();

        sections.Select(section => section.Order).Distinct().Count().ShouldBe(3);
        sections.Single(section => section.Id == "ticketing").Order.ShouldBe(70);
        sections.ShouldAllBe(section => section.Order != 10 && section.Order != 20 && section.Order != 25 && section.Order != 30 && section.Order != 40);
    }

    [Fact]
    public void Legacy_kb_settings_path_redirects_to_public_access_and_keeps_other_query_keys()
    {
        var projectId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var uri = $"https://localhost/panel/admin/helpdesk/projects/{projectId:D}/kb-settings?culture=fa&returnUrl=%2Fpanel";

        ProjectSettingsSections.TryCreateLegacyRedirect(uri, projectId, out var target).ShouldBeTrue();

        target.ShouldBe($"/panel/admin/helpdesk/projects/{projectId:D}/settings?culture=fa&returnUrl=%2Fpanel&section=public-access");
    }

    [Fact]
    public void Legacy_categories_path_redirects_to_the_menu_section()
    {
        var projectId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var uri = $"https://localhost/panel/admin/helpdesk/kb/projects/{projectId:D}/categories?lang=en";

        ProjectSettingsSections.TryCreateLegacyRedirect(uri, projectId, out var target).ShouldBeTrue();

        target.ShouldBe($"/panel/admin/helpdesk/projects/{projectId:D}/settings?lang=en&section=menu");
    }

    [Fact]
    public void Legacy_tab_query_becomes_the_section_query_and_drops_tab()
    {
        var projectId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var uri = $"https://localhost/panel/admin/helpdesk/projects/{projectId:D}/settings?tab=routes&culture=ar";

        ProjectSettingsSections.TryCreateLegacyRedirect(uri, projectId, out var target).ShouldBeTrue();

        target.ShouldBe($"/panel/admin/helpdesk/projects/{projectId:D}/settings?culture=ar&section=public-access");
    }

    [Fact]
    public void An_explicit_section_wins_over_a_forced_legacy_path()
    {
        var projectId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var uri = $"https://localhost/panel/admin/helpdesk/projects/{projectId:D}/kb-settings?section=languages&culture=fa";

        ProjectSettingsSections.TryCreateLegacyRedirect(uri, projectId, out var target).ShouldBeTrue();

        target.ShouldBe($"/panel/admin/helpdesk/projects/{projectId:D}/settings?section=languages&culture=fa");
    }

    [Fact]
    public void A_ticketing_sla_tab_opens_the_ticketing_section_and_keeps_the_block()
    {
        var projectId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var uri = $"https://localhost/panel/admin/helpdesk/projects/{projectId:D}/settings?tab=ticketing-sla";

        ProjectSettingsSections.TryCreateLegacyRedirect(uri, projectId, out var target).ShouldBeTrue();

        target.ShouldBe($"/panel/admin/helpdesk/projects/{projectId:D}/settings?section=ticketing&block=ticketing-sla");
    }

    [Fact]
    public void A_ticketing_intake_tab_opens_the_ticketing_section_and_keeps_the_block()
    {
        var projectId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        var uri = $"https://localhost/panel/admin/helpdesk/projects/{projectId:D}/settings?tab=ticketing-intake";

        ProjectSettingsSections.TryCreateLegacyRedirect(uri, projectId, out var target).ShouldBeTrue();

        target.ShouldBe($"/panel/admin/helpdesk/projects/{projectId:D}/settings?section=ticketing&block=ticketing-intake");
        ProjectSettingsSections.BlockId("ticketing-intake").ShouldBe("ticketing-intake");
    }

    [Fact]
    public void A_canonical_settings_address_is_not_redirected()
    {
        var projectId = Guid.NewGuid();
        var uri = $"https://localhost/panel/admin/helpdesk/projects/{projectId:D}/settings?section=languages&culture=es";

        ProjectSettingsSections.TryCreateLegacyRedirect(uri, projectId, out var target).ShouldBeFalse();
        target.ShouldBeEmpty();
    }

    [Fact]
    public void A_path_for_another_project_is_left_alone()
    {
        var projectId = Guid.NewGuid();
        var other = Guid.NewGuid();
        var uri = $"https://localhost/panel/admin/helpdesk/projects/{other:D}/kb-settings";

        ProjectSettingsSections.TryCreateLegacyRedirect(uri, projectId, out _).ShouldBeFalse();
    }

    [Fact]
    public void General_label_in_fa_and_other_cultures_compose_the_button()
    {
        var fa = ReadTexts("src/SufiChain.SufiPlatform.HelpDesk.Domain.Shared/Localization/HelpDesk/fa.json");
        var en = ReadTexts("src/SufiChain.SufiPlatform.HelpDesk.Domain.Shared/Localization/HelpDesk/en.json");
        var ar = ReadTexts("src/SufiChain.SufiPlatform.HelpDesk.Domain.Shared/Localization/HelpDesk/ar.json");
        var es = ReadTexts("src/SufiChain.SufiPlatform.HelpDesk.Domain.Shared/Localization/HelpDesk/es.json");

        fa["HelpDesk:Section.General"].ShouldBe("اطلاعات پایه");
        en["HelpDesk:Section.General"].ShouldBe("General");
        ar["HelpDesk:Section.General"].ShouldBe("الإعدادات الأساسية");
        es["HelpDesk:Section.General"].ShouldBe("General");
        fa["HelpDesk:GoToGeneralSection"].ShouldBe("رفتن به اطلاعات پایه");
        string.Format(en["HelpDesk:GoToGeneralSection"], en["HelpDesk:Section.General"]).ShouldBe("Go to General");
        string.Format(ar["HelpDesk:GoToGeneralSection"], ar["HelpDesk:Section.General"]).ShouldBe("الانتقال إلى الإعدادات الأساسية");
        string.Format(es["HelpDesk:GoToGeneralSection"], es["HelpDesk:Section.General"]).ShouldBe("Ir a General");
        fa["HelpDesk:Section.Ticketing"].ShouldBe("تیکتینگ");
        fa["HelpDesk:Section.LiveChatInboxes"].ShouldContain("\u200c");
        string.Format(fa["HelpDesk:SlugRequiredForPublicUrl"], fa["HelpDesk:Section.General"])
            .ShouldBe("برای داشتن نشانی عمومی، اول «نامک» پروژه را در بخش «اطلاعات پایه» وارد کنید.");
    }

    private static Dictionary<string, string> ReadTexts(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "modules", "helpdesk", relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                using var document = JsonDocument.Parse(File.ReadAllText(candidate));
                return document.RootElement.GetProperty("texts").EnumerateObject()
                    .ToDictionary(property => property.Name, property => property.Value.GetString() ?? string.Empty);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
