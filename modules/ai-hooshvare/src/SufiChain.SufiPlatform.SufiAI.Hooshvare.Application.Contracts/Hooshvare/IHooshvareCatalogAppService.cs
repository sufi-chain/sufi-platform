using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{
    public interface IHooshvareCatalogAppService : IApplicationService
    {
        Task<HooshvareCatalogItemDto> GetAsync(Guid id);

        /// <summary>
        /// Editor and binding paths: the definition exists for this tenant.
        /// Availability (enabled, feature) is not required.
        /// </summary>
        Task<HooshvareCatalogItemDto> FindExistingAsync(Guid id);

        Task<HooshvareCatalogItemDto> GetByKeyAsync(string key);

        Task<List<HooshvareCatalogItemDto>> GetListAsync(GetHooshvareCatalogInput input);
    }
}

