using System.Threading;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

/// <summary>
/// Keeps a post's rich-text autosave from writing over a code-view save.
/// A code save cancels the pending generation, and the echo from pushing that
/// HTML back into the rich editor is not scheduled as another save.
/// </summary>
public sealed class CmsPostSaveCoordinator
{
    private int _epoch;
    private bool _suppressNextEcho;
    private readonly SemaphoreSlim _write = new(1, 1);

    public int Epoch => Volatile.Read(ref _epoch);

    public int CancelPendingRichAutosave() => Interlocked.Increment(ref _epoch);

    public void ExpectSetDocumentEcho() => _suppressNextEcho = true;

    public bool ShouldScheduleAutosave(string? html, string? savedDraft, bool readOnly)
    {
        if (_suppressNextEcho)
        {
            _suppressNextEcho = false;
            return false;
        }

        if (readOnly)
        {
            return false;
        }

        return !string.Equals(html ?? string.Empty, savedDraft ?? string.Empty, StringComparison.Ordinal);
    }

    public bool ShouldRun(int scheduledEpoch) => scheduledEpoch == Volatile.Read(ref _epoch);

    public async Task<IDisposable> EnterWriteAsync()
    {
        await _write.WaitAsync();
        return new Releaser(_write);
    }

    private sealed class Releaser : IDisposable
    {
        private readonly SemaphoreSlim _gate;

        public Releaser(SemaphoreSlim gate) => _gate = gate;

        public void Dispose() => _gate.Release();
    }
}
