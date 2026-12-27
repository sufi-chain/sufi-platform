using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Maps;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;

public partial class TicketCommentContent
{
    [Parameter]
    public string? Body { get; set; }

    [Parameter]
    public IReadOnlyList<TicketAttachmentDto>? Attachments { get; set; }

    [Parameter]
    public RenderFragment<TicketAttachmentDto>? AttachmentActions { get; set; }

    [Parameter]
    public string? Class { get; set; }

    private SbGeoPosition? _location;
    private string? _displayBody;

    protected override void OnParametersSet()
    {
        if (TicketLocationBody.TryParse(Body, out var location))
        {
            _location = location;
            _displayBody = null;
            return;
        }

        _location = null;
        _displayBody = ShouldHideBodyAsRedundantFilename(Body, Attachments) ? null : Body;
    }

    private static bool ShouldHideBodyAsRedundantFilename(
        string? body,
        IReadOnlyList<TicketAttachmentDto>? attachments)
    {
        if (string.IsNullOrWhiteSpace(body) || attachments is not { Count: > 0 })
        {
            return false;
        }

        var trimmed = body.Trim();
        return attachments.Any(a =>
            !string.IsNullOrWhiteSpace(a.FileName) &&
            string.Equals(a.FileName.Trim(), trimmed, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsImageMime(string? mimeType) =>
        !string.IsNullOrWhiteSpace(mimeType) &&
        mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);

    private static string GetAttachmentClass(TicketAttachmentDto attachment) =>
        IsImageMime(attachment.MimeType)
            ? "ticket-comment-content__attachment ticket-comment-content__attachment--image"
            : "ticket-comment-content__attachment ticket-comment-content__attachment--file";
}
