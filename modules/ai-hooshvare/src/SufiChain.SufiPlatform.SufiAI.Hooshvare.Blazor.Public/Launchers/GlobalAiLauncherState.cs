using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;

/// <summary>
/// Circuit-scoped hooshvare drawer. One session and transcript per hooshvare.
/// </summary>
public sealed class GlobalAiLauncherState
{
    private readonly Dictionary<Guid, Guid> _sessions = new();
    private readonly Dictionary<Guid, ChatMessengerState> _transcripts = new();

    public bool IsOpen { get; private set; }

    public Guid? SelectedHooshvareId { get; private set; }

    public void Open() => IsOpen = true;

    public void Close() => IsOpen = false;

    public void Toggle() => IsOpen = !IsOpen;

    public void Select(Guid hooshvareId) => SelectedHooshvareId = hooshvareId;

    public void ClearSelection() => SelectedHooshvareId = null;

    public Guid? SessionFor(Guid hooshvareId) =>
        _sessions.TryGetValue(hooshvareId, out var sessionId) ? sessionId : null;

    public void RememberSession(Guid hooshvareId, Guid sessionId) => _sessions[hooshvareId] = sessionId;

    public ChatMessengerState TranscriptFor(Guid hooshvareId)
    {
        if (!_transcripts.TryGetValue(hooshvareId, out var transcript))
        {
            transcript = new ChatMessengerState();
            _transcripts[hooshvareId] = transcript;
        }

        return transcript;
    }
}
