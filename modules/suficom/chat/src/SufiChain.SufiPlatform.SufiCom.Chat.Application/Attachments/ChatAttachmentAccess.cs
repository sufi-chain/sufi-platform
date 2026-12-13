using System;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

public static class ChatAttachmentAccess
{
    public static bool MayRead(bool isActiveParticipant, bool linkedOnSession, bool isChatAttachment)
    {
        return isActiveParticipant && linkedOnSession && isChatAttachment;
    }

    public static string ContentPath(Guid sessionId, Guid fileId, Guid? tenantId, string? visitorToken = null)
    {
        var path = $"/api/chat/sessions/{sessionId:D}/attachments/{fileId:D}";
        var query = new List<string>();
        if (tenantId.HasValue)
        {
            query.Add($"__tenant={tenantId.Value:N}");
        }

        if (!string.IsNullOrWhiteSpace(visitorToken))
        {
            query.Add("visitorToken=" + Uri.EscapeDataString(visitorToken));
        }

        if (query.Count > 0)
        {
            path += "?" + string.Join("&", query);
        }

        return path;
    }
}
