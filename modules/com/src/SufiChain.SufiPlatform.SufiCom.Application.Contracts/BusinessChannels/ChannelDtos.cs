using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;

namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

public class ChannelDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Guid? OwningTeamId { get; set; }

    public string? OwningTeamName { get; set; }

    public Guid? DefaultQueueId { get; set; }

    public string? DefaultQueueName { get; set; }

    public Guid? BotId { get; set; }

    public string? BotName { get; set; }

    public string? DisplayName { get; set; }

    public string? Signature { get; set; }

    public bool IsEnabled { get; set; }

    public List<ChannelConnectorDto> Connectors { get; set; } = new();
}

public class ChannelConnectorDto
{
    public Guid Id { get; set; }

    public ChannelConnectorType ConnectorType { get; set; }

    public string ExternalAccountKey { get; set; } = string.Empty;
}

public class CreateChannelInput
{
    [Required]
    [StringLength(ChannelConsts.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    public Guid? OwningTeamId { get; set; }

    public Guid? DefaultQueueId { get; set; }

    public Guid? BotId { get; set; }

    [StringLength(ChannelConsts.MaxDisplayNameLength)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(ChannelConsts.MaxSignatureLength)]
    public string Signature { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }
}

public class UpdateChannelInput
{
    [Required]
    [StringLength(ChannelConsts.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    public Guid? OwningTeamId { get; set; }

    public Guid? DefaultQueueId { get; set; }

    public Guid? BotId { get; set; }

    [StringLength(ChannelConsts.MaxDisplayNameLength)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(ChannelConsts.MaxSignatureLength)]
    public string Signature { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }
}

public class ChannelOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class ChannelFormOptionsDto
{
    public List<ChannelOptionDto> Teams { get; set; } = new();

    public List<ChannelOptionDto> Queues { get; set; } = new();

    public List<ChannelOptionDto> Bots { get; set; } = new();

    public List<ChannelOptionDto> TelegramUsers { get; set; } = new();

    public List<ChannelOptionDto> TelegramBots { get; set; } = new();

    public List<ChannelOptionDto> LiveChatInboxes { get; set; } = new();
}

public class BindChannelAccountInput
{
    [Required]
    public ChannelConnectorType ConnectorType { get; set; }

    [Required]
    [StringLength(ChannelConsts.MaxExternalAccountKeyLength)]
    public string ExternalAccountKey { get; set; } = string.Empty;
}

public class CreateOperatorQueueInput
{
    [Required]
    [StringLength(ChannelConsts.MaxNameLength)]
    public string Name { get; set; } = string.Empty;
}
