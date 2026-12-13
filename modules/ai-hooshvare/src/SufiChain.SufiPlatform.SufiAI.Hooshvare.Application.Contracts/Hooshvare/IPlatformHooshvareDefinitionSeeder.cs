using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{
    public interface IPlatformHooshvareDefinitionSeeder : ITransientDependency
    {
        Task SeedAsync(
            PlatformHooshvareSeedDefinition definition,
            DataSeedContext context,
            CancellationToken cancellationToken = default);
    }
}

