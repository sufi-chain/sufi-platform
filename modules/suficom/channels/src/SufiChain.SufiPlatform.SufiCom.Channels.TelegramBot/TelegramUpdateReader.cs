using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

public static class TelegramUpdateReader
{
    public static TelegramUpdate Read(JsonElement root)
    {
        if (root.TryGetProperty("callback_query", out var callback))
        {
            var message = callback.TryGetProperty("message", out var messageElement) ? messageElement : default;
            return new TelegramUpdate
            {
                CallbackQueryId = Text(callback, "id"),
                CallbackData = Text(callback, "data"),
                UserId = NestedId(callback, "from"),
                UserName = PersonName(callback, "from"),
                ChatId = message.ValueKind == JsonValueKind.Object ? NestedId(message, "chat") : string.Empty,
                MessageId = message.ValueKind == JsonValueKind.Object ? TextOrNumber(message, "message_id") : string.Empty
            };
        }

        if (root.TryGetProperty("message", out var messageNode))
        {
            var update = new TelegramUpdate
            {
                Text = FirstText(messageNode),
                UserId = NestedId(messageNode, "from"),
                UserName = PersonName(messageNode, "from"),
                ChatId = NestedId(messageNode, "chat"),
                ChatTitle = ChatText(messageNode, "title"),
                ChatType = ChatText(messageNode, "type"),
                MessageId = TextOrNumber(messageNode, "message_id")
            };
            AddFile(update, messageNode, "document", image: false);
            AddFile(update, messageNode, "video", image: false);
            AddFile(update, messageNode, "voice", image: false);
            AddFile(update, messageNode, "audio", image: false);
            AddFile(update, messageNode, "animation", image: false);
            AddPhoto(update, messageNode);
            return update;
        }

        return new TelegramUpdate();
    }

    private static void AddPhoto(TelegramUpdate update, JsonElement message)
    {
        if (!message.TryGetProperty("photo", out var photos) || photos.ValueKind != JsonValueKind.Array || photos.GetArrayLength() == 0)
        {
            return;
        }

        var largest = photos[photos.GetArrayLength() - 1];
        var fileId = Text(largest, "file_id");
        if (string.IsNullOrWhiteSpace(fileId))
        {
            return;
        }

        update.Files.Add(new TelegramInboundFile
        {
            FileId = fileId,
            MimeType = "image/jpeg",
            FileSize = Size(largest),
            IsImage = true
        });
    }

    private static void AddFile(TelegramUpdate update, JsonElement message, string property, bool image)
    {
        if (!message.TryGetProperty(property, out var file) || file.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var fileId = Text(file, "file_id");
        if (string.IsNullOrWhiteSpace(fileId))
        {
            return;
        }

        update.Files.Add(new TelegramInboundFile
        {
            FileId = fileId,
            FileName = Text(file, "file_name"),
            MimeType = Text(file, "mime_type"),
            FileSize = Size(file),
            IsImage = image
        });
    }

    private static string ChatText(JsonElement message, string name)
    {
        return message.ValueKind == JsonValueKind.Object &&
               message.TryGetProperty("chat", out var chat)
            ? Text(chat, name)
            : string.Empty;
    }

    private static string FirstText(JsonElement message)
    {
        var text = Text(message, "text");
        return string.IsNullOrWhiteSpace(text) ? Text(message, "caption") : text;
    }

    private static string Text(JsonElement element, string name)
    {
        return element.ValueKind == JsonValueKind.Object &&
               element.TryGetProperty(name, out var value) &&
               value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;
    }

    private static string TextOrNumber(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var value))
        {
            return string.Empty;
        }

        return value.ValueKind == JsonValueKind.Number ? value.GetRawText() : value.ToString();
    }

    private static long? Size(JsonElement element)
    {
        if (!element.TryGetProperty("file_size", out var size) || !size.TryGetInt64(out var bytes))
        {
            return null;
        }

        return bytes;
    }

    private static string NestedId(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var child) || !child.TryGetProperty("id", out var id))
        {
            return string.Empty;
        }

        return id.ValueKind == JsonValueKind.Number ? id.GetRawText() : id.ToString();
    }

    private static string PersonName(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var person))
        {
            return string.Empty;
        }

        var first = Text(person, "first_name");
        var last = Text(person, "last_name");
        var combined = string.Join(' ', new[] { first, last }.Where(part => !string.IsNullOrWhiteSpace(part)));
        if (!string.IsNullOrWhiteSpace(combined))
        {
            return combined;
        }

        return Text(person, "username");
    }
}

public sealed class TelegramUpdate
{
    public string ChatId { get; set; } = string.Empty;

    public string ChatTitle { get; set; } = string.Empty;

    public string ChatType { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public string MessageId { get; set; } = string.Empty;

    public string CallbackData { get; set; } = string.Empty;

    public string CallbackQueryId { get; set; } = string.Empty;

    public List<TelegramInboundFile> Files { get; set; } = new();
}

public sealed class TelegramInboundFile
{
    public string FileId { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string MimeType { get; set; } = string.Empty;

    public long? FileSize { get; set; }

    public bool IsImage { get; set; }
}
