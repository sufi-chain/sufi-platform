using Microsoft.EntityFrameworkCore;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using Volo.Abp.Data;

using Volo.Abp.Domain.Repositories.EntityFrameworkCore;

using Volo.Abp.EntityFrameworkCore;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore.Hooshvare;



public class EfCoreHooshvareRagProjectBindingRepository :

    EfCoreRepository<IAIHooshvareDbContext, HooshvareRagProjectBinding, Guid>,

    IHooshvareRagProjectBindingRepository

{

    public EfCoreHooshvareRagProjectBindingRepository(

        IDbContextProvider<IAIHooshvareDbContext> dbContextProvider)

        : base(dbContextProvider)

    {

    }



    public virtual async Task<HooshvareRagProjectBinding?> FindAsync(

        Guid hooshvareId,

        Guid projectId,

        string sourceName,

        bool includeDetails = false,

        CancellationToken cancellationToken = default)

    {

        return await (await GetQueryableAsync())

            .FirstOrDefaultAsync(

                x => x.HooshvareId == hooshvareId &&

                     x.ProjectId == projectId &&

                     x.SourceName == sourceName,

                GetCancellationToken(cancellationToken));

    }



    public virtual async Task<List<HooshvareRagProjectBinding>> GetListByHooshvareAsync(

        Guid hooshvareId,

        string? sourceName = null,

        bool includeDisabled = false,

        CancellationToken cancellationToken = default)

    {

        return await (await GetQueryableAsync())

            .Where(x => x.HooshvareId == hooshvareId)

            .WhereIf(!string.IsNullOrWhiteSpace(sourceName), x => x.SourceName == sourceName)

            .WhereIf(!includeDisabled, x => x.IsEnabled)

            .OrderBy(x => x.ProjectId)

            .ToListAsync(GetCancellationToken(cancellationToken));

    }



    public virtual async Task<List<HooshvareRagProjectBinding>> GetListByProjectAsync(

        Guid projectId,

        string? sourceName = null,

        bool includeDisabled = false,

        CancellationToken cancellationToken = default)

    {

        return await (await GetQueryableAsync())

            .Where(x => x.ProjectId == projectId)

            .WhereIf(!string.IsNullOrWhiteSpace(sourceName), x => x.SourceName == sourceName)

            .WhereIf(!includeDisabled, x => x.IsEnabled)

            .OrderBy(x => x.HooshvareId)

            .ToListAsync(GetCancellationToken(cancellationToken));

    }

}

