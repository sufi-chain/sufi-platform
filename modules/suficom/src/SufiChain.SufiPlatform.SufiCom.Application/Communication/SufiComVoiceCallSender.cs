using System.Collections.Generic;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.VoiceCall;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Bridges <see cref="IVoiceCallSender"/> to Communication voice provider infrastructure.
/// </summary>
public class SufiComVoiceCallSender : VoiceCallSenderBase, ITransientDependency
{
    protected ISufiComService SufiComService { get; }

    protected SufiComOtpService OtpService { get; }

    public SufiComVoiceCallSender(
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
        await OtpService.SendVoiceAsync(message);
    }

    protected override async Task SendVoiceCallAsync(
        string phoneNumber,
        string message,
        string? from,
        VoiceCallOptions? voiceOptions)
    {
        await SufiComService.SendVoiceCallAsync(new VoiceCallMessage
        {
            Phone = phoneNumber,
            Content = message,
            Metadata = new Dictionary<string, object>
            {
                ["Source"] = "SufiCom",
                ["Channel"] = "Voice"
            }
        });
    }

    protected override async Task SendVoiceCallWithAudioAsync(
        string phoneNumber,
        string audioFileUrl,
        string? from)
    {
        await SufiComService.SendVoiceCallAsync(new VoiceCallMessage
        {
            Phone = phoneNumber,
            Content = audioFileUrl,
            Metadata = new Dictionary<string, object>
            {
                ["Source"] = "SufiCom",
                ["Channel"] = "Voice",
                ["AudioUrl"] = audioFileUrl
            }
        });
    }
}
