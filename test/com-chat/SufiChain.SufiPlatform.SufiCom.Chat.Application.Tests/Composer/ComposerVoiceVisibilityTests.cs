using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Composer;

public class ComposerVoiceVisibilityTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void HideVoice_only_for_anonymous_mode(bool savedMode, bool hide)
    {
        ComposerVoiceVisibility.HideVoice(savedMode).ShouldBe(hide);
    }

    [Fact]
    public void Missing_transcription_keeps_the_slot_and_names_the_hint()
    {
        ComposerVoiceVisibility.CanRecord(true, true, true, false).ShouldBeFalse();
        ComposerVoiceVisibility.ShowSlot(hideVoice: false, canRecord: false, showDisabledHint: true)
            .ShouldBeTrue();
        ComposerVoiceVisibility.UnavailableReasonKey(false, true)
            .ShouldBe(ComposerVoiceVisibility.NoTranscriptionKey);
    }

    [Fact]
    public void Missing_session_does_not_hide_the_microphone()
    {
        ComposerVoiceVisibility.HideVoice(savedMode: true).ShouldBeFalse();
        ComposerVoiceVisibility.UnavailableReasonKey(true, false)
            .ShouldBe(ComposerVoiceVisibility.SelectSessionKey);
    }

    [Fact]
    public void Assistant_audio_off_uses_the_disabled_hint()
    {
        ComposerVoiceVisibility.UnavailableReasonKey(true, true, composerAudioAllowed: false)
            .ShouldBe(ComposerVoiceVisibility.VoiceOffKey);
    }

    [Fact]
    public void Workspace_chat_no_longer_hides_voice_for_a_missing_route()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(),
            "modules/ai/src/SufiChain.SufiPlatform.SufiAI.Blazor/Pages/AI/WorkspaceChat.razor.cs"));
        source.ShouldContain("ComposerVoiceVisibility.HideVoice(_savedMode)");
        source.ShouldNotContain("HideVoice => !_savedMode || !_hasTranscriptionRoute");
    }

    [Fact]
    public void Assistant_pane_keeps_a_disabled_microphone()
    {
        var markup = File.ReadAllText(Path.Combine(RepoRoot(),
            "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareChatPane.razor"));
        markup.ShouldContain("HideVoice=\"false\"");
        markup.ShouldContain("VoiceUnavailableHint");
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}
