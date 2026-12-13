using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Html;

/// <summary>
/// Reads an uploaded HTML section in small chunks.
/// Blazor Server's circuit rejects one client-to-server message above the SignalR default (32 KB).
/// An 8 KB read stays under that limit. Callers must not buffer the stream with a larger copy.
/// </summary>
public static class CmsHtmlSectionText
{
    public const int ReadChunkBytes = 8 * 1024;

    public static async Task<string> ReadAllTextAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream == null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        var buffer = new byte[ReadChunkBytes];
        var decoder = Encoding.UTF8.GetDecoder();
        var builder = new StringBuilder();
        var charBuffer = new char[Encoding.UTF8.GetMaxCharCount(buffer.Length)];
        var sawBom = false;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            var offset = 0;
            var count = read;
            if (!sawBom)
            {
                sawBom = true;
                if (read >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF)
                {
                    offset = 3;
                    count -= 3;
                }
            }

            AppendChars(decoder, buffer, offset, count, charBuffer, builder, flush: false);
        }

        AppendChars(decoder, Array.Empty<byte>(), 0, 0, charBuffer, builder, flush: true);
        return builder.ToString();
    }

    private static void AppendChars(Decoder decoder, byte[] buffer, int offset, int count, char[] charBuffer, StringBuilder builder, bool flush)
    {
        var written = decoder.GetChars(buffer, offset, count, charBuffer, 0, flush);
        if (written == 0)
        {
            return;
        }

        if (builder.Length > CMSConsts.MaxHtmlLength - written)
        {
            throw new BusinessException(CMSErrorCodes.HtmlSectionTooLarge)
                .WithData("max", CMSConsts.MaxHtmlLength);
        }

        builder.Append(charBuffer, 0, written);
    }
}
