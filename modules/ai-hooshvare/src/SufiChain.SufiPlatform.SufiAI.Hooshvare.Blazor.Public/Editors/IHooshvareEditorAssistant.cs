using SufiChain.SufiBlazor.Contracts.Editors;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;

public interface IHooshvareEditorAssistant
{
    string HooshvareKey { get; }

    Task<IReadOnlyList<HooshvareEditorPreset>> GetPresetsAsync(CancellationToken cancellationToken = default);

    Task<HooshvareEditorResult> RunAsync(HooshvareEditorRequest request, CancellationToken cancellationToken = default);
}

public sealed class HooshvareEditorPreset
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string Action { get; set; } = "suggest";
}

public sealed class HooshvareEditorRequest
{
    public string HooshvareKey { get; set; } = "";
    public string Action { get; set; } = "suggest";
    public string Prompt { get; set; } = "";
    public string Document { get; set; } = "";
    public string? Selection { get; set; }
    public SbContentFormat ContentFormat { get; set; } = SbContentFormat.Markdown;
    public string? Culture { get; set; }
}

public sealed class HooshvareEditorResult
{
    public string? ReplacementText { get; set; }
    public bool ReplaceDocument { get; set; }
    public bool RequiresDiffReview { get; set; }
    public string? OriginalText { get; set; }
    public string? Message { get; set; }
    public List<SbEditorSuggestion> Suggestions { get; set; } = new();
}
