namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services;

/// <summary>Why an automated path is touching knowledge-base articles.</summary>
public enum KnowledgeBaseAutomatedCaller
{
    Agent = 1,
    Import = 2,
    Sync = 3,
    AiModerator = 4
}

/// <summary>
/// Marks the current async flow as an automated knowledge-base caller.
/// Import, user-guide sync, and the article AI moderator enter this scope.
/// Agent and MCP calls are detected separately from the agent call ambient.
/// </summary>
public static class KnowledgeBasePublicationAmbient
{
    private static readonly AsyncLocal<KnowledgeBaseAutomatedCaller?> CurrentCaller = new();

    public static bool IsAutomated => CurrentCaller.Value.HasValue;

    public static KnowledgeBaseAutomatedCaller? Caller => CurrentCaller.Value;

    public static IDisposable Begin(KnowledgeBaseAutomatedCaller caller)
    {
        var previous = CurrentCaller.Value;
        CurrentCaller.Value = caller;
        return new Restore(previous);
    }

    private sealed class Restore : IDisposable
    {
        private readonly KnowledgeBaseAutomatedCaller? _previous;
        private bool _disposed;

        public Restore(KnowledgeBaseAutomatedCaller? previous)
        {
            _previous = previous;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CurrentCaller.Value = _previous;
        }
    }
}
