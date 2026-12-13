using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Default no-op progress reporter. Replaced by chat's SignalR bridge when SufiCom Chat is loaded.
/// </summary>
[Dependency(TryRegister = true)]
public class NullHooshvareTurnProgressReporter : IHooshvareTurnProgressReporter, ISingletonDependency
{
    public Task ReportAsync(HooshvareTurnProgressDto progress, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
