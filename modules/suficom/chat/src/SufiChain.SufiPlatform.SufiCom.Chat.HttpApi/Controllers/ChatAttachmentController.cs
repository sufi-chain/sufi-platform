using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Controllers;

[Area(ChatRemoteServiceConsts.ModuleName)]
[Route("api/chat/sessions/{sessionId:guid}/attachments")]
[Authorize]
public class ChatAttachmentController : ChatController
{
    private readonly IChatAttachmentReadService _reads;

    public ChatAttachmentController(IChatAttachmentReadService reads)
    {
        _reads = reads;
    }

    [HttpGet("{fileId:guid}")]
    [AllowAnonymous]
    public virtual async Task<IActionResult> GetAsync(Guid sessionId, Guid fileId, [FromQuery] string? visitorToken)
    {
        var content = await _reads.ReadAsync(sessionId, fileId, visitorToken);
        if (!content.IsAllowed)
        {
            return Forbid();
        }

        if (content.Content == null || content.Content.Length == 0)
        {
            return NotFound();
        }

        var mimeType = string.IsNullOrWhiteSpace(content.MimeType)
            ? "application/octet-stream"
            : content.MimeType;
        if (string.IsNullOrWhiteSpace(content.FileName))
        {
            return File(content.Content, mimeType);
        }

        return File(content.Content, mimeType, content.FileName);
    }
}
