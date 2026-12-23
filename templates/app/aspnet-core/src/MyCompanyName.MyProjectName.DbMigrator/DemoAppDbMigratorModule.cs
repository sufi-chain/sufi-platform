// <TEMPLATE-REMOVE IF-NOT="db:efcore">
using MyCompanyName.MyProjectName.EntityFrameworkCore;
// </TEMPLATE-REMOVE>
// <TEMPLATE-REMOVE IF-NOT="db:mongodb">
using MyCompanyName.MyProjectName.MongoDB;
// </TEMPLATE-REMOVE>
using SufiChain.SufiPlatform.Account;
using SufiChain.SufiPlatform.AuditLogging;
using SufiChain.SufiPlatform.Calendar;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.Permissions;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.ShortLinks;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace MyCompanyName.MyProjectName.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    // <TEMPLATE-REMOVE IF-NOT="db:efcore">
    typeof(DemoAppEntityFrameworkCoreModule),
    // </TEMPLATE-REMOVE>
    // <TEMPLATE-REMOVE IF-NOT="db:mongodb">
    typeof(DemoAppMongoDbModule),
    // </TEMPLATE-REMOVE>
    typeof(DemoAppApplicationContractsModule),
    // Load application contracts/providers so DbMigrator can seed every Sufi Platform permission.
    typeof(SufiFileManagerApplicationModule),
    typeof(SufiAuditLoggingApplicationModule),
    typeof(SufiBackgroundJobsApplicationModule),
    typeof(SufiIdentityApplicationModule),
    typeof(SufiTenantsApplicationModule),
    typeof(SufiLocalizationApplicationModule),
    typeof(SufiShortLinksApplicationModule),
    typeof(SufiCalendarApplicationModule),
    typeof(SufiCalendarAssistantModule),
    typeof(SufiAccountApplicationModule),
    typeof(SufiFeaturesApplicationModule),
    typeof(SufiPermissionsApplicationModule),
    typeof(SufiSettingsApplicationModule),
    typeof(SufiAIApplicationModule)
)]
public class DemoAppDbMigratorModule : AbpModule
{
}
