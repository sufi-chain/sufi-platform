using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

public interface ITelegramBotConnectionAppService : IApplicationService
{
    Task<List<TelegramBotConnectionDto>> GetListAsync();

    Task<TelegramBotConnectionDto> GetAsync(Guid id);

    Task<TelegramBotConnectionDto> CreateAsync(CreateTelegramBotConnectionInput input);

    Task<TelegramBotConnectionDto> UpdateAsync(Guid id, UpdateTelegramBotConnectionInput input);

    Task SetEnabledAsync(Guid id, bool isEnabled);

    Task DeleteAsync(Guid id);
}
