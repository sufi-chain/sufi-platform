using System.Text.Json;
using System.Text.Json.Serialization;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

public class EditorAiProposalMetadata
{
    [JsonPropertyName("contentKind")]
    public string ContentKind { get; set; } = "kbArticleProposal";

    [JsonPropertyName("articleId")]
    public Guid ArticleId { get; set; }

    [JsonPropertyName("projectId")]
    public Guid ProjectId { get; set; }

    [JsonPropertyName("action")]
    public EditorAiActionType Action { get; set; }

    [JsonPropertyName("originalMarkdown")]
    public string? OriginalMarkdown { get; set; }

    [JsonPropertyName("suggestedMarkdown")]
    public string? SuggestedMarkdown { get; set; }

    [JsonPropertyName("requiresDiffReview")]
    public bool RequiresDiffReview { get; set; }

    [JsonPropertyName("selectionStart")]
    public int? SelectionStart { get; set; }

    [JsonPropertyName("selectionEnd")]
    public int? SelectionEnd { get; set; }

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string ToJson()
    {
        return JsonSerializer.Serialize(this, SerializerOptions);
    }

    public static EditorAiProposalMetadata? TryParse(string? metadataJson)
    {
        if (string.IsNullOrWhiteSpace(metadataJson))
        {
            return null;
        }

        try
        {
            var metadata = JsonSerializer.Deserialize<EditorAiProposalMetadata>(metadataJson, SerializerOptions);
            return string.Equals(metadata?.ContentKind, "kbArticleProposal", StringComparison.OrdinalIgnoreCase)
                ? metadata
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
