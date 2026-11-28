using System.Text;

namespace SufiChain.SufiPlatform.FileManager.Controllers;

/// <summary>
/// Content type and Content-Disposition values for file download responses.
/// The disposition value is ASCII so a Persian file name can be sent under RFC 5987.
/// </summary>
public static class FileDownloadHeaders
{
    public const string OctetStream = "application/octet-stream";

    public static string NormalizeContentType(string? mimeType)
    {
        if (string.IsNullOrWhiteSpace(mimeType))
        {
            return OctetStream;
        }

        var trimmed = mimeType.Trim();
        foreach (var ch in trimmed)
        {
            if (ch < ' ' || ch > '~')
            {
                return OctetStream;
            }
        }

        return trimmed;
    }

    /// <summary>
    /// Font files stored as octet-stream still download as <c>font/*</c> so <c>@font-face</c> can use them.
    /// </summary>
    public static string ContentType(string? fileName, string? mimeType)
    {
        var normalized = NormalizeContentType(mimeType);
        var fromName = FontContentType(fileName);
        if (fromName != null && normalized == OctetStream)
        {
            return fromName;
        }

        return fromName != null && normalized.StartsWith("font/", StringComparison.OrdinalIgnoreCase)
            ? fromName
            : normalized;
    }

    public static bool IsWebFont(string? fileName, string? mimeType) =>
        ContentType(fileName, mimeType).StartsWith("font/", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Public web fonts are inline. Every other file, including a private font, stays an attachment.
    /// </summary>
    public static string DispositionFor(string fileName, string? mimeType, bool publicStructure) =>
        publicStructure && IsWebFont(fileName, mimeType) ? Inline(fileName) : Attachment(fileName);

    public static string Inline(string fileName) => Disposition("inline", fileName);

    public static string Attachment(string fileName) => Disposition("attachment", fileName);

    private static string? FontContentType(string? fileName)
    {
        return Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant() switch
        {
            ".woff2" => "font/woff2",
            ".woff" => "font/woff",
            ".ttf" => "font/ttf",
            ".otf" => "font/otf",
            _ => null
        };
    }

    private static string Disposition(string kind, string fileName)
    {
        var safeName = SanitizeFileName(fileName);
        var fallback = ToAsciiFallback(safeName);
        var encoded = EncodeRfc5987(safeName);
        return $"{kind}; filename=\"{fallback}\"; filename*=UTF-8''{encoded}";
    }

    private static string SanitizeFileName(string fileName)
    {
        var name = fileName.Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal)
            .Trim();
        name = Path.GetFileName(name);
        if (string.IsNullOrWhiteSpace(name) || name is "." or "..")
        {
            return "download";
        }

        return name;
    }

    private static string ToAsciiFallback(string fileName)
    {
        var builder = new StringBuilder(fileName.Length);
        foreach (var ch in fileName)
        {
            if (ch is >= ' ' and <= '~' and not '"' and not '\\')
            {
                builder.Append(ch);
            }
            else
            {
                builder.Append('_');
            }
        }

        var fallback = builder.ToString().Trim();
        return fallback.Length == 0 ? "download" : fallback;
    }

    private static string EncodeRfc5987(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var builder = new StringBuilder(bytes.Length * 3);
        foreach (var b in bytes)
        {
            if (IsAttrChar(b))
            {
                builder.Append((char)b);
            }
            else
            {
                builder.Append('%');
                builder.Append(b.ToString("X2"));
            }
        }

        return builder.ToString();
    }

    private static bool IsAttrChar(byte b) =>
        b is >= (byte)'a' and <= (byte)'z'
            or >= (byte)'A' and <= (byte)'Z'
            or >= (byte)'0' and <= (byte)'9'
            or (byte)'!' or (byte)'#' or (byte)'$' or (byte)'&' or (byte)'+' or (byte)'-'
            or (byte)'.' or (byte)'^' or (byte)'_' or (byte)'`' or (byte)'|' or (byte)'~';
}
