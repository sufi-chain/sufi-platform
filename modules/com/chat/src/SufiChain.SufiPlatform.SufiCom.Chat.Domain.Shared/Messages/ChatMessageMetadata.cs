using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public enum ChatMessageContentKind
{
    Text = 0,
    Location = 1,
    Voice = 2,
    Mixed = 3,
    QuestionCard = 4
}

public class ChatMessageLocationMetadata
{
    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public double? AccuracyMeters { get; set; }

    public string? Label { get; set; }
}

public class ChatMessageVoiceMetadata
{
    public int DurationSeconds { get; set; }

    public string MimeType { get; set; } = "audio/webm";
}

public class ChatMessageQuestionReplyMetadata
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}

public class ChatMessageQuestionCardMetadata
{
    public bool AllowCustomAnswer { get; set; }

    public bool IsAnswered { get; set; }

    public string? SelectedReplyValue { get; set; }

    public string? AnswerText { get; set; }

    public List<ChatMessageQuestionReplyMetadata> Replies { get; set; } = new();
}

public class ChatMessageMetadataModel
{
    public ChatMessageContentKind ContentKind { get; set; } = ChatMessageContentKind.Text;

    public ChatMessageLocationMetadata? Location { get; set; }

    public ChatMessageVoiceMetadata? Voice { get; set; }

    public ChatMessageQuestionCardMetadata? QuestionCard { get; set; }
}

public static class ChatMessageMetadata
{
    public static ChatMessageMetadataModel CreateLocation(
        double latitude,
        double longitude,
        double? accuracyMeters = null,
        string? label = null)
    {
        return new ChatMessageMetadataModel
        {
            ContentKind = ChatMessageContentKind.Location,
            Location = new ChatMessageLocationMetadata
            {
                Latitude = latitude,
                Longitude = longitude,
                AccuracyMeters = accuracyMeters,
                Label = label
            }
        };
    }

    public static ChatMessageMetadataModel CreateVoice(int durationSeconds, string mimeType)
    {
        return new ChatMessageMetadataModel
        {
            ContentKind = ChatMessageContentKind.Voice,
            Voice = new ChatMessageVoiceMetadata
            {
                DurationSeconds = durationSeconds,
                MimeType = mimeType
            }
        };
    }

    public static ChatMessageMetadataModel CreateQuestionCard(ChatMessageQuestionCardMetadata? card = null)
    {
        return new ChatMessageMetadataModel
        {
            ContentKind = ChatMessageContentKind.QuestionCard,
            QuestionCard = card
        };
    }

    public static ChatMessageMetadataModel CreateMixed(
        ChatMessageLocationMetadata? location = null,
        ChatMessageVoiceMetadata? voice = null)
    {
        return new ChatMessageMetadataModel
        {
            ContentKind = ChatMessageContentKind.Mixed,
            Location = location,
            Voice = voice
        };
    }

    public static ChatMessageMetadataModel? FromExtraProperties(IReadOnlyDictionary<string, object?> extraProperties)
    {
        var location = GetValue<ChatMessageLocationMetadata>(extraProperties, ChatMessageExtraPropertyKeys.Location);
        var voice = GetValue<ChatMessageVoiceMetadata>(extraProperties, ChatMessageExtraPropertyKeys.Voice);
        var questionCard = GetValue<ChatMessageQuestionCardMetadata>(extraProperties, ChatMessageExtraPropertyKeys.QuestionCard);

        if (!TryGetExtraProperty(extraProperties, ChatMessageExtraPropertyKeys.ContentKind, out var contentKindValue) ||
            !TryParseContentKind(contentKindValue, out var contentKind))
        {
            if (questionCard != null)
            {
                return new ChatMessageMetadataModel
                {
                    ContentKind = ChatMessageContentKind.QuestionCard,
                    QuestionCard = questionCard,
                    Voice = voice,
                    Location = location
                };
            }

            if (voice != null)
            {
                return new ChatMessageMetadataModel
                {
                    ContentKind = ChatMessageContentKind.Voice,
                    Voice = voice,
                    Location = location
                };
            }

            if (location != null)
            {
                return new ChatMessageMetadataModel
                {
                    ContentKind = ChatMessageContentKind.Location,
                    Location = location
                };
            }

            return null;
        }

        return new ChatMessageMetadataModel
        {
            ContentKind = contentKind,
            Location = location,
            Voice = voice,
            QuestionCard = questionCard
        };
    }

    public static string? GetOpenStreetMapUrl(ChatMessageLocationMetadata? location)
    {
        if (location == null)
        {
            return null;
        }

        return $"https://www.openstreetmap.org/?mlat={location.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}&mlon={location.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}#map=16/{location.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}/{location.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
    }

    private static bool TryGetExtraProperty(
        IReadOnlyDictionary<string, object?> extraProperties,
        string key,
        out object? value)
    {
        if (extraProperties.TryGetValue(key, out value))
        {
            return true;
        }

        foreach (var pair in extraProperties)
        {
            if (string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                value = pair.Value;
                return true;
            }
        }

        value = null;
        return false;
    }

    private static bool TryParseContentKind(object? contentKindValue, out ChatMessageContentKind contentKind)
    {
        contentKind = ChatMessageContentKind.Text;
        var raw = contentKindValue?.ToString();
        return !string.IsNullOrWhiteSpace(raw) &&
               Enum.TryParse(raw, ignoreCase: true, out contentKind);
    }

    private static T? GetValue<T>(IReadOnlyDictionary<string, object?> extraProperties, string key)
    {
        if (!TryGetExtraProperty(extraProperties, key, out var value) || value == null)
        {
            return default;
        }

        if (value is T typedValue)
        {
            return typedValue;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value));
        }
        catch (JsonException)
        {
            return default;
        }
    }
}
