using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.VoiceCall;

/// <summary>
/// Null implementation of voice call sender (does nothing)
/// </summary>
[Dependency(TryRegister = true)]
public class NullVoiceCallSender : IVoiceCallSender, ISingletonDependency
{
    public MessageType MessageType => MessageType.VoiceCall;
    
    public ILogger<NullVoiceCallSender> Logger { get; set; }

    public NullVoiceCallSender()
    {
        Logger = NullLogger<NullVoiceCallSender>.Instance;
    }

    public Task SendAsync(
        string phoneNumber,
        string message,
        string? from = null,
        VoiceCallOptions? voiceOptions = null,
        AdditionalMessageSendingArgs? additionalArgs = null)
    {
        Logger.LogWarning("NullVoiceCallSender: Skipping voice call to {PhoneNumber}", phoneNumber);
        return Task.CompletedTask;
    }

    public Task SendAudioAsync(
        string phoneNumber,
        string audioFileUrl,
        string? from = null,
        AdditionalMessageSendingArgs? additionalArgs = null)
    {
        Logger.LogWarning($"NullVoiceCallSender: Skipping audio call to {phoneNumber} with audio: {audioFileUrl}");
        return Task.CompletedTask;
    }

    public Task QueueAsync(
        string phoneNumber,
        string message,
        string? from = null,
        VoiceCallOptions? voiceOptions = null,
        AdditionalMessageSendingArgs? additionalArgs = null)
    {
        Logger.LogWarning("NullVoiceCallSender: Skipping voice call queue to {PhoneNumber}", phoneNumber);
        return Task.CompletedTask;
    }

    public Task SendOtpAsync(OtpMessage message)
    {
        Logger.LogWarning("NullVoiceCallSender: Skipping OTP call to {Phone}", message.Phone);
        return Task.CompletedTask;
    }
}
