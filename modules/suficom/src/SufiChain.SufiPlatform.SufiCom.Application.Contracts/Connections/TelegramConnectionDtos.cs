using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

public class TelegramConnectionDto : EntityDto<Guid>
{
    public Guid? TenantId { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string RoleLabel { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    public bool IsDefaultOutbound { get; set; }

    public TelegramAuthState AuthState { get; set; }

    public DateTime? FloodWaitUntil { get; set; }

    public bool SpamRestricted { get; set; }

    public string? ForeignSessionKey { get; set; }

    public DateTime? LastHealthAt { get; set; }

    public string? LastErrorCode { get; set; }

    public DateTime? LastWipedAt { get; set; }

    public DateTime CreationTime { get; set; }
}

public class CreateTelegramConnectionInput
{
    public string PhoneNumber { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string RoleLabel { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public bool IsDefaultOutbound { get; set; } = false;
}

public class UpdateTelegramConnectionInput
{
    public string DisplayName { get; set; } = string.Empty;

    public string RoleLabel { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;
}

public class SubmitTelegramCodeInput
{
    public string Code { get; set; } = string.Empty;
}

public class SubmitTelegramPasswordInput
{
    public string Password { get; set; } = string.Empty;
}

public class SetTelegramDefaultOutboundInput
{
    public bool IsDefaultOutbound { get; set; } = true;
}
