using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Email;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Connectors;

public class ChatEmailInboundThreadResolver : IEmailInboundThreadResolver, ITransientDependency
{
    protected IChatSessionRepository SessionRepository { get; }

    public ChatEmailInboundThreadResolver(IChatSessionRepository sessionRepository)
    {
        SessionRepository = sessionRepository;
    }

    public virtual async Task<string> ResolveExternalThreadIdAsync(
        Guid? tenantId,
        string messageId,
        string? inReplyTo,
        string? references,
        CancellationToken cancellationToken = default)
    {
        var match = await ResolveOwnerAsync(tenantId, messageId, inReplyTo, references, cancellationToken);
        return match.ExternalThreadId;
    }

    public virtual async Task<EmailInboundThreadMatch> ResolveOwnerAsync(
        Guid? tenantId,
        string messageId,
        string? inReplyTo,
        string? references,
        CancellationToken cancellationToken = default)
    {
        var lookupIds = EmailThreadResolver.BuildLookupIds(messageId, inReplyTo, references);
        var existingSession = await SessionRepository.FindEmailSessionByReferenceAsync(
            ChannelNames.Email,
            lookupIds,
            cancellationToken);

        if (existingSession != null)
        {
            return new EmailInboundThreadMatch
            {
                FoundExisting = true,
                OwningTenantId = existingSession.TenantId,
                ExternalThreadId = existingSession.GetConnectorMetadata()?.ExternalThreadId
                    ?? EmailThreadResolver.ResolveExternalThreadId(messageId, inReplyTo, references)
            };
        }

        return new EmailInboundThreadMatch
        {
            FoundExisting = false,
            OwningTenantId = tenantId,
            ExternalThreadId = EmailThreadResolver.ResolveExternalThreadId(messageId, inReplyTo, references)
        };
    }
}
