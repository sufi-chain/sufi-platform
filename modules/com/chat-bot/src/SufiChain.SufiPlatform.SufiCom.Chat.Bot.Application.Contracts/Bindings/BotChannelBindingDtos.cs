using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;

public class BotChannelBindingDto : FullAuditedEntityDto<Guid>
{
    public Guid BotDefinitionId { get; set; }

    public BotChannelType ChannelType { get; set; }

    public BotPresentation Presentation { get; set; }

    public string BindingKey { get; set; } = string.Empty;

    public string? ConnectorName { get; set; }

    public string? ExternalBotId { get; set; }

    public bool HasSecret { get; set; }

    public bool IsEnabled { get; set; }

    /// <summary>
    /// True when this save or re-register had a bot token but <c>TelegramBot:WebhookUrl</c> was empty.
    /// Not stored.
    /// </summary>
    public bool WebhookUrlMissing { get; set; }

    /// <summary>True when TelegramBot:WebhookUrl is set but is not /api/telegram-bot/webhook/{bindingId}.</summary>
    public bool WebhookUrlInvalid { get; set; }
}

public class CreateBotChannelBindingInput
{
    [Required]
    public Guid BotDefinitionId { get; set; }

    public BotChannelType ChannelType { get; set; }

    public BotPresentation Presentation { get; set; }

    [Required]
    [StringLength(ChatBotConsts.MaxBindingKeyLength)]
    public string BindingKey { get; set; } = string.Empty;

    [StringLength(ChatBotConsts.MaxConnectorNameLength)]
    public string? ConnectorName { get; set; }

    [StringLength(ChatBotConsts.MaxExternalBotIdLength)]
    public string? ExternalBotId { get; set; }

    [StringLength(ChatBotConsts.MaxSecretLength)]
    public string? Secret { get; set; }

    /// <summary>Telegram bot token. Stored encrypted. Never returned by the API.</summary>
    [StringLength(ChatBotConsts.MaxSecretLength)]
    public string? BotToken { get; set; }

    public bool IsEnabled { get; set; } = true;
}

public class UpdateBotChannelBindingInput
{
    public BotChannelType ChannelType { get; set; }

    public BotPresentation Presentation { get; set; }

    [Required]
    [StringLength(ChatBotConsts.MaxBindingKeyLength)]
    public string BindingKey { get; set; } = string.Empty;

    [StringLength(ChatBotConsts.MaxConnectorNameLength)]
    public string? ConnectorName { get; set; }

    [StringLength(ChatBotConsts.MaxExternalBotIdLength)]
    public string? ExternalBotId { get; set; }

    /// <summary>Null keeps the stored secret. An empty string clears it.</summary>
    [StringLength(ChatBotConsts.MaxSecretLength)]
    public string? Secret { get; set; }

    /// <summary>Null keeps the stored bot token. An empty string clears it.</summary>
    [StringLength(ChatBotConsts.MaxSecretLength)]
    public string? BotToken { get; set; }

    public bool IsEnabled { get; set; }
}
