using Shouldly;
using SufiChain.SufiPlatform.Data;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.Data.Tests;

public class SufiDataConventionsTests
{
    [Fact]
    public void Common_event_tables_use_the_SufiEvents_names()
    {
        SufiCommonDbProperties.EventInboxTableName.ShouldBe("SufiEvents.Inbox");
        SufiCommonDbProperties.EventOutboxTableName.ShouldBe("SufiEvents.Outbox");
        AbpCommonDbProperties.DbTablePrefix.ShouldBe("SufiEvents.");
    }

    [Fact]
    public void Mcp_tools_map_to_the_owning_module_resource()
    {
        McpToolLocalizationResourceMap.GetResourceName("calendar.search").ShouldBe("Calendar");
        McpToolLocalizationResourceMap.GetResourceName("contacts.lookup").ShouldBe("SufiCRMContacts");
        McpToolLocalizationResourceMap.GetResourceName("forms.submit").ShouldBe("SufiForms");
        McpToolLocalizationResourceMap.GetResourceName("cms.page").ShouldBe("SufiCMS");
        McpToolLocalizationResourceMap.GetResourceName("helpdesk.article").ShouldBe("KnowledgeBase");
        McpToolLocalizationResourceMap.GetResourceName("unknown.tool").ShouldBe("AI");
    }

    [Fact]
    public void Data_module_depends_on_abp_settings()
    {
        var dependsOn = typeof(SufiDataModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), inherit: false)
            .Cast<DependsOnAttribute>()
            .SelectMany(attribute => attribute.DependedTypes);

        dependsOn.ShouldContain(typeof(AbpSettingsModule));
        dependsOn.ShouldContain(typeof(AbpDataModule));
    }
}
