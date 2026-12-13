using System.Collections.Generic;

using System.Threading;

using System.Threading.Tasks;

using Volo.Abp.Application.Services;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{

    public interface IHooshvareRuntimeAppService : IApplicationService

    {

        Task<HooshvareRuntimeResultDto> SendAsync(

            HooshvareRuntimeRequestDto input,

            CancellationToken cancellationToken = default);

        Task<HooshvareRuntimeResultDto> CompleteAgentTurnAsync(
            ChatAgentDirectTurnRequestDto input,
            CancellationToken cancellationToken = default);



#if !NETSTANDARD2_0

        IAsyncEnumerable<HooshvareRuntimeResultDto> StreamAsync(

            HooshvareRuntimeRequestDto input,

            CancellationToken cancellationToken = default);

#endif

    }

}

