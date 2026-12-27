using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

/// <summary>
/// Download path stored on a ticket attachment so the portal can open the file without a File Manager lookup.
/// </summary>
public static class TicketAttachmentLink
{
    public static string DownloadPath(Guid fileId) =>
        $"/api/file-manager/file-items/{fileId}/download";

    public static string WithToken(Guid fileId, string? token)
    {
        var path = DownloadPath(fileId);
        if (string.IsNullOrWhiteSpace(token))
        {
            return path;
        }

        return path + "?token=" + Uri.EscapeDataString(token);
    }

    public static async Task StampAsync(
        IFileStorageIntegrationService files,
        IEnumerable<TicketCommentDto> comments)
    {
        foreach (var comment in comments)
        {
            if (comment.Attachments == null)
            {
                continue;
            }

            foreach (var attachment in comment.Attachments)
            {
                if (attachment.FileId == Guid.Empty)
                {
                    continue;
                }

                var token = await files.GetAccessTokenAsync(attachment.FileId);
                attachment.Url = WithToken(attachment.FileId, token);
            }
        }
    }
}
