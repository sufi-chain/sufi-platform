using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Admin application service for managing tenant Telegram user-account connections.
/// All auth-flow steps are forwarded to the ForeignHost via <see cref="ITelegramForeignGateway"/>.
/// </summary>
public interface ITelegramConnectionAppService : IApplicationService
{
    Task<List<TelegramConnectionDto>> GetListAsync();

    Task<TelegramConnectionDto> GetAsync(Guid id);

    Task<TelegramConnectionDto> CreateAsync(CreateTelegramConnectionInput input);

    Task<TelegramConnectionDto> UpdateAsync(Guid id, UpdateTelegramConnectionInput input);

    Task DeleteAsync(Guid id);

    /// <summary>Prepares a TDLib client on the ForeignHost and transitions toward WaitPhone/WaitCode.</summary>
    Task<TelegramConnectionDto> PrepareConnectionAsync(Guid id);

    Task<TelegramConnectionDto> SubmitCodeAsync(Guid id, SubmitTelegramCodeInput input);

    Task<TelegramConnectionDto> SubmitPasswordAsync(Guid id, SubmitTelegramPasswordInput input);

    Task<TelegramConnectionDto> DisconnectAsync(Guid id);

    Task<TelegramConnectionDto> SetDefaultOutboundAsync(Guid id, SetTelegramDefaultOutboundInput input);

    Task<TelegramConnectionDto> SetEnabledAsync(Guid id, bool isEnabled);

    /// <summary>
    /// Clears the PeerFlood / spam-restriction flag on a connection so cold first-contact sends
    /// can resume. Admin-only (Phase 5). Typically called after an operator confirms Telegram has
    /// lifted the restriction on the account.
    /// </summary>
    Task<TelegramConnectionDto> ClearSpamRestrictionAsync(Guid id);
}
