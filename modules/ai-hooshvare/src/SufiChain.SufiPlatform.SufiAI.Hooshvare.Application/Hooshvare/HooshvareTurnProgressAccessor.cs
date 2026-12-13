using System.Threading;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareTurnProgressAccessor : IHooshvareTurnProgressAccessor, ISingletonDependency
{
    private static readonly AsyncLocal<HooshvareTurnProgressScope?> CurrentScope = new();

    public HooshvareTurnProgressScope? Current => CurrentScope.Value;

    public IDisposable Begin(Guid? chatSessionId, Guid? tenantId = null)
    {
        var previous = CurrentScope.Value;
        CurrentScope.Value = new HooshvareTurnProgressScope(chatSessionId, tenantId);
        return new DisposeAction(() => CurrentScope.Value = previous);
    }

    public IDisposable BeginTurn(Guid turnId, Guid userId, Guid? tenantId = null)
    {
        if (turnId == Guid.Empty) throw new ArgumentException("A turn id is required.", nameof(turnId));
        if (userId == Guid.Empty) throw new ArgumentException("A user id is required.", nameof(userId));
        var previous = CurrentScope.Value;
        CurrentScope.Value = new HooshvareTurnProgressScope(null, tenantId, turnId, userId);
        return new DisposeAction(() => CurrentScope.Value = previous);
    }
}
