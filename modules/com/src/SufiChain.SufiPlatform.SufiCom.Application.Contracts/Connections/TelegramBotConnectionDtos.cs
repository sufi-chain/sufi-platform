using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiCom.Connections;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

public class TelegramBotConnectionDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? BotUsername { get; set; }

    public bool IsEnabled { get; set; }

    /// <summary>True when an encrypted token is stored. The token itself is never returned.</summary>
    public bool HasToken { get; set; }
}

public class CreateTelegramBotConnectionInput
{
    [Required]
    [StringLength(TelegramBotConnectionConsts.MaxDisplayNameLength)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    public string BotToken { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }
}

public class UpdateTelegramBotConnectionInput
{
    [Required]
    [StringLength(TelegramBotConnectionConsts.MaxDisplayNameLength)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Empty keeps the stored token. A new value replaces it and is not returned.</summary>
    public string? BotToken { get; set; }

    public bool IsEnabled { get; set; }
}
