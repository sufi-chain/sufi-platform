using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.BusinessChannels;

public interface IChannelAppService : IApplicationService
{
    Task<List<ChannelDto>> GetListAsync();

    Task<ChannelDto> GetAsync(Guid id);

    Task<ChannelFormOptionsDto> GetFormOptionsAsync();

    Task<ChannelOptionDto> CreateQueueAsync(CreateOperatorQueueInput input);

    Task DeleteQueueAsync(Guid id);

    Task<ChannelDto> CreateAsync(CreateChannelInput input);

    Task<ChannelDto> UpdateAsync(Guid id, UpdateChannelInput input);

    Task<ChannelDto> SetEnabledAsync(Guid id, bool isEnabled);

    Task<ChannelDto> BindAccountAsync(Guid id, BindChannelAccountInput input);

    Task<ChannelDto> UnbindAccountAsync(Guid id, Guid connectorId);

    Task DeleteAsync(Guid id);
}
