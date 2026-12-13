namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

/// <summary>
/// Named composer slot presets. Profiles choose which actions render;
/// <see cref="SufiChain.SufiPlatform.SufiCom.Chat.Composer.ChatComposerCapabilitiesDto"/> still gates attach/voice/location.
/// </summary>
public enum ChatComposerProfile
{
    Messenger,
    LiveChatVisitor,
    LiveChatOperator,
    Hooshvare,
    Ticketing,
    Comment
}
