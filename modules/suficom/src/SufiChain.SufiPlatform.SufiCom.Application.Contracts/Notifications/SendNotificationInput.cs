using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Composes a notification to be fanned out across the selected channels.
/// Either a template (<see cref="TemplateName"/>) or literal content (<see cref="Title"/>/<see cref="Body"/>)
/// must be provided; when both are present the template takes precedence for rendering.
/// </summary>
public class SendNotificationInput : IValidatableObject
{
    /// <summary>
    /// Publishing module name shown in delivery logs / inbox source.
    /// Defaults to "SufiCom.Admin" when left empty.
    /// </summary>
    [StringLength(128)]
    public string Source { get; set; } = "SufiCom.Admin";

    /// <summary>
    /// Logical grouping used in delivery logs / inbox tags.
    /// </summary>
    [StringLength(128)]
    public string? Category { get; set; }

    /// <summary>
    /// Optional localization culture hint used when rendering templates.
    /// </summary>
    [StringLength(10)]
    public string? Culture { get; set; }

    /// <summary>
    /// Channel flags. At least one must be set.
    /// </summary>
    public NotificationChannels Channels { get; set; } = NotificationChannels.InApp;

    /// <summary>
    /// Notification severity shared across channels.
    /// </summary>
    public NotificationSeverity Severity { get; set; } = NotificationSeverity.Info;

    /// <summary>
    /// Template root name (e.g. "SufiCom.Announcement"). Each channel handler
    /// resolves its own suffix. When set, overrides <see cref="Title"/>/<see cref="Body"/>
    /// for rendered content.
    /// </summary>
    [StringLength(256)]
    public string? TemplateName { get; set; }

    /// <summary>
    /// Template key per channel name (<c>Email</c>, <c>Sms</c>, <c>Voice</c>, <c>Telegram</c>, <c>InApp</c>).
    /// When a channel has no entry, <see cref="TemplateName"/> is used.
    /// </summary>
    public Dictionary<string, string> ChannelTemplates { get; set; } = new();

    /// <summary>
    /// Template data bag (variable name -> value). Values are coerced to the
    /// template variable types by the rendering pipeline.
    /// </summary>
    public Dictionary<string, object> TemplateData { get; set; } = new();

    /// <summary>
    /// Fallback / literal title used for the InApp channel and email subject
    /// when no template is selected.
    /// </summary>
    [StringLength(256)]
    public string? Title { get; set; }

    /// <summary>
    /// Fallback / literal body used for InApp, email, SMS and voice content
    /// when no template is selected.
    /// </summary>
    public string? Body { get; set; }

    /// <summary>
    /// Optional navigation URL attached to the in-app inbox row.
    /// </summary>
    [StringLength(512)]
    public string? Url { get; set; }

    /// <summary>
    /// When true, the InApp channel targets all users of the current tenant
    /// and <see cref="Recipients"/> is ignored for that channel.
    /// </summary>
    public bool ToAllUsers { get; set; }

    /// <summary>
    /// Explicit recipients. Each recipient may carry a UserId (InApp), Email (Email)
    /// and/or PhoneNumber (Sms/Voice) depending on the selected channels.
    /// </summary>
    public List<NotificationRecipientInput> Recipients { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var localizer = validationContext.GetService(typeof(IStringLocalizer<SufiComResource>)) as IStringLocalizer;
        return NotificationEmailRules.Validate(this, key => localizer == null ? key : localizer[key].Value);
    }
}
