using System.Collections.Generic;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Sms;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Bridges <see cref="ISmsSender"/> to Communication provider infrastructure.
/// </summary>
public class SufiComSmsSender : SmsSenderBase, ITransientDependency
{
    protected ISufiComService SufiComService { get; }

    protected SufiComOtpService OtpService { get; }

    public SufiComSmsSender(
        IBackgroundJobManager backgroundJobManager,
        ISufiComService sufiComService,
        SufiComOtpService otpService)
        : base(backgroundJobManager)
    {
        SufiComService = sufiComService;
        OtpService = otpService;
    }

    public override async Task SendOtpAsync(OtpMessage message)
    {
        await OtpService.SendSmsAsync(message);
    }

    protected override async Task SendSmsAsync(string phoneNumber, string message, string? from)
    {
        await SufiComService.SendSmsAsync(new SmsMessage
        {
            Phone = phoneNumber,
            Content = message,
            Metadata = new Dictionary<string, object>
            {
                ["Source"] = "SufiCom",
                ["Channel"] = "Sms"
            }
        });
    }
}
