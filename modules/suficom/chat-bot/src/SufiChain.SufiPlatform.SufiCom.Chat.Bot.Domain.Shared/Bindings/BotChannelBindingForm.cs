using SufiChain.SufiPlatform.SufiCom.Chat.Bot;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;

/// <summary>
/// Edit state for the channel binding form. A successful save returns to a blank new binding
/// so a second Save cannot insert the same key again.
/// </summary>
public sealed class BotChannelBindingForm
{
    public Guid? EditingId { get; private set; }

    public string Key { get; set; } = string.Empty;

    public string Secret { get; set; } = string.Empty;

    public string BotToken { get; set; } = string.Empty;

    public BotChannelType Channel { get; set; } = BotChannelType.Chat;

    public BotPresentation Presentation { get; set; } = BotPresentation.Chat;

    public bool Enabled { get; set; } = true;

    public bool IsNew => EditingId == null;

    public bool ShouldCreate => EditingId == null;

    public void BeginEdit(Guid id, string key, BotChannelType channel, BotPresentation presentation, bool enabled)
    {
        EditingId = id;
        Key = key;
        Channel = channel;
        Presentation = presentation;
        Enabled = enabled;
        Secret = string.Empty;
        BotToken = string.Empty;
    }

    public void CompleteSave()
    {
        EditingId = null;
        Key = string.Empty;
        Secret = string.Empty;
        BotToken = string.Empty;
        Channel = BotChannelType.Chat;
        Presentation = BotPresentation.Chat;
        Enabled = true;
    }

    public void Cancel() => CompleteSave();
}
