using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.UI;
using SufiChain.SufiPlatform.Validation;
using Volo.Abp.Domain;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;
namespace SufiChain.SufiPlatform.SufiFinance;
[DependsOn(typeof(SufiUiDomainSharedModule), typeof(SufiValidationModule), typeof(AbpDddDomainSharedModule))]
public class SufiFinanceDomainSharedModule : AbpModule
{
 public override void ConfigureServices(ServiceConfigurationContext context)
 {
  Configure<AbpVirtualFileSystemOptions>(o => o.FileSets.AddEmbedded<SufiFinanceDomainSharedModule>());
  Configure<AbpLocalizationOptions>(o => o.Resources.Add<SufiFinanceResource>("en").AddBaseTypes(typeof(UI.Localization.SufiFrameworkResource)).AddVirtualJson("/Localization/SufiFinance"));
  Configure<AbpExceptionLocalizationOptions>(o => o.MapCodeNamespace(SufiFinanceErrorCodes.Namespace, typeof(SufiFinanceResource)));
 }
}
