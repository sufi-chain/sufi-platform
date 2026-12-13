using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public interface IPlatformHooshvareSeedValidator : ITransientDependency
{
    Task ValidateAsync(
        PlatformHooshvareSeedDefinition definition,
        CancellationToken cancellationToken = default);
}
