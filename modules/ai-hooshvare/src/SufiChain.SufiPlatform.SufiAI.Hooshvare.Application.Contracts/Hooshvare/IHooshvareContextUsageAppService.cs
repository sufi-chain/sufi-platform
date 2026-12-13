using System;

using System.Collections.Generic;

using System.Threading.Tasks;

using Volo.Abp.Application.Services;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{

    public interface IHooshvareContextUsageAppService : IApplicationService

    {

        Task<HooshvareContextSessionDto?> GetSessionUsageAsync(Guid sessionId);

        Task<HooshvareContextSessionDto> EnsureDeskSessionAsync(Guid sessionId);

        Task RecordDeskTurnAsync(RecordDeskContextTurnInput input);



        Task<HooshvareContextSessionDto> SummarizeSessionAsync(Guid sessionId);



        Task<HooshvareContextSessionDto> StartNewSessionAsync(StartNewHooshvareContextSessionInput input);



        Task<HooshvareContextSessionDto> ClearSessionContextAsync(Guid sessionId);



        Task<List<HooshvareContextTurnDto>> GetTurnsAsync(Guid sessionId);

    }

    public class RecordDeskContextTurnInput
    {
        public Guid SessionId { get; set; }

        public string? Model { get; set; }

        public int? InputTokens { get; set; }

        public int? OutputTokens { get; set; }

        public int? TotalTokens { get; set; }

        public bool UsedMcp { get; set; }

        public long DurationMs { get; set; }

        public string? FinishReason { get; set; }
    }

}

