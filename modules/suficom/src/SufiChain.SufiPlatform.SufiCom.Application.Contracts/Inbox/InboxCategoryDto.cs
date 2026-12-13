using System;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Inbox notification category (backed by a tags-management tag).
/// </summary>
public class InboxCategoryDto
{
    /// <summary>
    /// Tag id
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Category (tag) name
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Localized category display name
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Optional display color
    /// </summary>
    public string? Color { get; set; }
}
