using System.IO;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

/// <summary>
/// Ticket attachments the portal and agent composers accept.
/// Empty and generic browser MIME types are rewritten from the extension so a text file is not dropped.
/// </summary>
public static class TicketAttachmentTypePolicy
{
    private static readonly Dictionary<string, string> MimeByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        ["jpg"] = "image/jpeg",
        ["jpeg"] = "image/jpeg",
        ["png"] = "image/png",
        ["gif"] = "image/gif",
        ["webp"] = "image/webp",
        ["pdf"] = "application/pdf",
        ["docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ["txt"] = "text/plain",
        ["md"] = "text/markdown",
        ["mp4"] = "video/mp4",
        ["webm"] = "video/webm",
        ["mov"] = "video/quicktime"
    };

    public static string RequireMime(string? fileName, string? mimeType)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty).TrimStart('.').ToLowerInvariant();
        if (!MimeByExtension.TryGetValue(extension, out var expected))
        {
            throw Reject(fileName);
        }

        var raw = StripParameters(mimeType);
        if (string.IsNullOrEmpty(raw) || raw == "application/octet-stream")
        {
            return expected;
        }

        if (raw == expected || IsTextAlias(extension, raw))
        {
            return raw;
        }

        throw Reject(fileName);
    }

    private static bool IsTextAlias(string extension, string mime) =>
        extension is "txt" or "md" && mime is "text/plain" or "text/markdown";

    private static string StripParameters(string? mimeType)
    {
        var value = (mimeType ?? string.Empty).Trim();
        var semi = value.IndexOf(';');
        if (semi >= 0)
        {
            value = value[..semi];
        }

        return value.Trim().ToLowerInvariant();
    }

    private static Exception Reject(string? fileName) =>
        new BusinessException(TicketingErrorCodes.AttachmentTypeNotAllowed)
            .WithData("FileName", string.IsNullOrWhiteSpace(fileName) ? "file" : Path.GetFileName(fileName));
}
