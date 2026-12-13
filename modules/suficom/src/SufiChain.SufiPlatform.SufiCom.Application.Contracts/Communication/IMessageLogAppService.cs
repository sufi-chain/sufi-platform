using System;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Application service for querying message logs (SMS, Voice, Email, etc.)
/// </summary>
public interface IMessageLogAppService : IApplicationService
{
    /// <summary>
    /// Get paginated list of message logs with filtering
    /// </summary>
    /// <param name="input">Filter and pagination input</param>
    /// <returns>Paged result of message logs</returns>
    Task<PagedResultDto<MessageLogDto>> GetListAsync(GetMessageLogsInput input);
    
    /// <summary>
    /// Get detailed information about a specific message log
    /// </summary>
    /// <param name="id">Log ID</param>
    /// <param name="messageType">Message type to determine which repository to query</param>
    /// <returns>Message log details</returns>
    Task<MessageLogDto> GetAsync(Guid id, MessageType messageType);
}

