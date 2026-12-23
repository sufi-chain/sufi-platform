using SufiChain.SufiPlatform.Users;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

using Volo.Abp.Domain;
namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[DependsOn(
    typeof(SufiCRMDomainSharedModule),
    typeof(SufiUsersAbstractionModule),
    typeof(AbpDddDomainSharedModule)
)]
public class SufiCRMContactsDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<SufiCRMContactsDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<ContactsResource>("en")
                .AddBaseTypes(typeof(CrmResource))
                .AddVirtualJson("/Localization/Contacts");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace(ContactsErrorCodes.Namespace, typeof(ContactsResource));
            options.MapCodeNamespace("SufiCRM", typeof(ContactsResource));
        });
    }
}
