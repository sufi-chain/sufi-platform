namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Culture-specific seed text for a platform hooshvare (display name, system prompt, shortcuts).
/// </summary>
public class HooshvareSeedTexts
{
    public IReadOnlyDictionary<string, string> DisplayName { get; set; }
        = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> SystemPrompt { get; set; }
        = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Shortcuts { get; set; }
        = new Dictionary<string, IReadOnlyDictionary<string, string>>();
}
