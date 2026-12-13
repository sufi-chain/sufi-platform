namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// Links a Telegram or email chat sender to a CRM contact.
/// This is not an application service and is not exposed over HTTP.
/// The inbound email worker has no user, and an anonymous contact-create API would be public.
/// </summary>
public interface IChannelSenderContactMatcher
{
    Task<ChannelSenderContactDto?> MatchOrCreateAsync(
        MatchChannelSenderContactInput input,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChannelSenderContactDto>> GetManyAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);
}

public class MatchChannelSenderContactInput
{
    public string? Email { get; set; }

    public string? TelegramUserId { get; set; }

    public string? DisplayName { get; set; }
}

public class ChannelSenderContactDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? TelegramUserId { get; set; }

    public bool Created { get; set; }
}
