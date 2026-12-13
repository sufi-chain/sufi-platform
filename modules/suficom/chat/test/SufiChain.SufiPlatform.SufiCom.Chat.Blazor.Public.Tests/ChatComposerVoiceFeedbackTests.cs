namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatComposerVoiceFeedbackTests
{
    [Fact]
    public void Composer_MicClick_ShowsRecordingState()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposer.razor.cs");
        var method = code.IndexOf("Task StartVoiceRecordingAsync", StringComparison.Ordinal);
        Assert.True(method >= 0);
        var body = code.Substring(method, Math.Min(900, code.Length - method));
        var flag = body.IndexOf("_isRecordingVoice = true", StringComparison.Ordinal);
        var start = body.IndexOf("ComposerJs.StartVoiceRecordingAsync()", StringComparison.Ordinal);
        Assert.True(flag >= 0 && start > flag);
        var razor = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposerVoiceButton.razor");
        Assert.Contains("chat-composer-voice-toolbar__timer", razor, StringComparison.Ordinal);
        Assert.Contains("Composer:StopRecording", razor, StringComparison.Ordinal);
    }

    [Fact]
    public void Composer_MicPermissionDenied_ShowsLocalizedError()
    {
        var code = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposer.razor.cs");
        Assert.Contains("CHAT_MICROPHONE_PERMISSION_DENIED", code, StringComparison.Ordinal);
        Assert.Contains("_voiceError = message", code, StringComparison.Ordinal);
        Assert.Contains("Composer:VoiceDisabled", code, StringComparison.Ordinal);
        var razor = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public/Components/ChatComposer.razor");
        Assert.Contains("role=\"alert\"", razor, StringComparison.Ordinal);
        Assert.Contains("_voiceError", razor, StringComparison.Ordinal);
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !(Directory.Exists(Path.Combine(dir.FullName, "modules")) &&
                 File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx"))))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar)));
    }
}
