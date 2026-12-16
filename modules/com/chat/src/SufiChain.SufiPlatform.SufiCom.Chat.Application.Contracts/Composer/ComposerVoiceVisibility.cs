namespace SufiChain.SufiPlatform.SufiCom.Chat.Composer;

/// <summary>
/// When the composer shows the microphone. A missing transcription route
/// keeps the button visible and disabled instead of hiding it.
/// </summary>
public static class ComposerVoiceVisibility
{
    public const string NoTranscriptionKey = "Composer:NoTranscriptionModel";

    public const string SelectSessionKey = "Composer:SelectSessionForVoice";

    public const string VoiceOffKey = "Composer:VoiceDisabled";

    public static bool HideVoice(bool savedMode) => !savedMode;

    public static bool CanRecord(
        bool composerAllowsVoice,
        bool savedMode,
        bool hasSelectedSession,
        bool hasTranscriptionRoute) =>
        composerAllowsVoice && savedMode && hasSelectedSession && hasTranscriptionRoute;

    public static bool ShowSlot(bool hideVoice, bool canRecord, bool showDisabledHint) =>
        !hideVoice && (canRecord || showDisabledHint);

    public static string? UnavailableReasonKey(
        bool hasTranscriptionRoute,
        bool hasSelectedSession,
        bool composerAudioAllowed = true)
    {
        if (!composerAudioAllowed)
        {
            return VoiceOffKey;
        }

        if (!hasTranscriptionRoute)
        {
            return NoTranscriptionKey;
        }

        if (!hasSelectedSession)
        {
            return SelectSessionKey;
        }

        return null;
    }
}
