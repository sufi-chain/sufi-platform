using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.Account;
using SufiChain.SufiPlatform.Captcha;
using SufiChain.SufiPlatform.Ddd;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.ShortLinks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[DependsOn(
    typeof(SufiDddApplicationModule),
    typeof(SufiCRMContactsApplicationContractsModule),
    typeof(SufiCRMContactsDomainModule),
    typeof(SufiShortLinksApplicationContractsModule),
    typeof(SufiAccountApplicationContractsModule),
    typeof(SufiCaptchaModule),
    typeof(HelpDeskLiveChatApplicationContractsModule),
    typeof(SufiIdentityApplicationContractsModule)
)]
public class SufiCRMContactsApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<ILiveChatCrmInvitationBridgeAppService>(
            sp => sp.GetRequiredService<ContactOnboardingBridgeAppService>());
    }
}
