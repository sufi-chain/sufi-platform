using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;

public class ChatTimeoutSettingsDto
{
    public int ResponseWaitSeconds { get; set; }

    /// <summary>Total cap for one assistant turn. Zero means no cap.</summary>
    public int TurnTimeoutSeconds { get; set; }

    public int TypingIndicatorTtlSeconds { get; set; }
    public int PresenceTtlSeconds { get; set; }
}

public interface IChatTimeoutSettingsAppService : IApplicationService
{
    Task<ChatTimeoutSettingsDto> GetAsync();
    Task UpdateAsync(ChatTimeoutSettingsDto input);
}
