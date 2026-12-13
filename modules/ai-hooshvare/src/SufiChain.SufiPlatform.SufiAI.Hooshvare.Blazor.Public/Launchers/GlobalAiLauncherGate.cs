using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;

public sealed class GlobalAiLauncherGate : IAiLauncherSuppression
{
    private int _count;

    public bool IsSuppressed => Volatile.Read(ref _count) > 0;

    public IDisposable Suppress()
    {
        Interlocked.Increment(ref _count);
        return new Release(this);
    }

    private void ReleaseOne() => Interlocked.Decrement(ref _count);

    private sealed class Release : IDisposable
    {
        private GlobalAiLauncherGate? _gate;

        public Release(GlobalAiLauncherGate gate) => _gate = gate;

        public void Dispose() => Interlocked.Exchange(ref _gate, null)?.ReleaseOne();
    }
}
