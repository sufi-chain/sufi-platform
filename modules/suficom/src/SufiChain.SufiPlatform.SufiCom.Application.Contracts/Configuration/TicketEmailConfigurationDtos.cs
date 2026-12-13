using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class TicketEmailConfigurationDto : EmailChannelConfigurationDto
{
    public Guid? ProjectId { get; set; }
}

public class UpdateTicketEmailConfigurationInput : UpdateEmailChannelConfigurationInput
{
    public Guid? ProjectId { get; set; }
}

public interface ITicketEmailConfigurationAppService : IApplicationService
{
    Task<TicketEmailConfigurationDto> GetAsync();

    Task UpdateAsync(UpdateTicketEmailConfigurationInput input);

    Task<EmailChannelTestResultDto> TestOutboundAsync(TestOutboundEmailChannelInput input);

    Task<EmailChannelTestResultDto> TestInboundAsync();
}
