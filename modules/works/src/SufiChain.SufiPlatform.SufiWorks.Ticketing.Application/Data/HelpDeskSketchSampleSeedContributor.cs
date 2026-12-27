using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;

public class HelpDeskSketchSampleSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly HelpDeskSketchSampleSeed _seed;

    public HelpDeskSketchSampleSeedContributor(HelpDeskSketchSampleSeed seed)
    {
        _seed = seed;
    }

    [UnitOfWork]
    public virtual Task SeedAsync(DataSeedContext context) => _seed.EnsureAsync();
}
