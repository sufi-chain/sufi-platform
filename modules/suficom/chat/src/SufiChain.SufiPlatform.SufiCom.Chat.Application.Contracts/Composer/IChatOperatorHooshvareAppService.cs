using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Composer;

public enum ChatOperatorHooshvareOperation
{
    Rewrite,
    ImproveTone,
    GenerateFromPrompt
}

public class ChatOperatorHooshvareInput
{
    [Required]
    public Guid SessionId { get; set; }

    public string? DraftText { get; set; }

    public string? Prompt { get; set; }

    public ChatOperatorHooshvareOperation Operation { get; set; } = ChatOperatorHooshvareOperation.Rewrite;
}

public class ChatOperatorHooshvareResultDto
{
    public string SuggestedText { get; set; } = string.Empty;

    public string? WorkspaceName { get; set; }

    public int? TotalTokens { get; set; }
}

public interface IChatOperatorHooshvareAppService : IApplicationService
{
    Task<ChatOperatorHooshvareResultDto> AssistAsync(ChatOperatorHooshvareInput input);
}
