using Volo.Abp.Domain.Repositories;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public interface IHooshvareRagProjectBindingRepository :

    IRepository<HooshvareRagProjectBinding, Guid>

{

    Task<HooshvareRagProjectBinding?> FindAsync(

        Guid hooshvareId,

        Guid projectId,

        string sourceName,

        bool includeDetails = false,

        CancellationToken cancellationToken = default);



    Task<List<HooshvareRagProjectBinding>> GetListByHooshvareAsync(

        Guid hooshvareId,

        string? sourceName = null,

        bool includeDisabled = false,

        CancellationToken cancellationToken = default);



    Task<List<HooshvareRagProjectBinding>> GetListByProjectAsync(

        Guid projectId,

        string? sourceName = null,

        bool includeDisabled = false,

        CancellationToken cancellationToken = default);

}

