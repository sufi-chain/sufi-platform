using SufiChain.SufiPlatform.SufiCom.Channels.Email.Inbound;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;



namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;



public class InboundEmailProcessor : ITransientDependency

{

    protected IInboundEmailClient InboundEmailClient { get; }

    // Ingestor, not IChannelInboundMessageAppService: the worker runs with no user, and the app
    // service requires ChatPermissions.Inbox.Manage (AbpAuthorizationException, sufi-chain#458).
    protected IChannelInboundMessageIngestor InboundMessageIngestor { get; }

    protected IEmailInboundThreadResolver ThreadResolver { get; }

    protected ICurrentTenant? CurrentTenant { get; }



    public InboundEmailProcessor(

        IInboundEmailClient inboundEmailClient,

        IChannelInboundMessageIngestor inboundMessageIngestor,

        IEmailInboundThreadResolver threadResolver)

        : this(inboundEmailClient, inboundMessageIngestor, threadResolver, currentTenant: null)

    {

    }



    public InboundEmailProcessor(

        IInboundEmailClient inboundEmailClient,

        IChannelInboundMessageIngestor inboundMessageIngestor,

        IEmailInboundThreadResolver threadResolver,

        ICurrentTenant? currentTenant)

    {

        InboundEmailClient = inboundEmailClient;

        InboundMessageIngestor = inboundMessageIngestor;

        ThreadResolver = threadResolver;

        CurrentTenant = currentTenant;

    }



    public virtual async Task ProcessAsync(

        EmailChannelConnectorRuntimeSettings settings,

        Guid? tenantId,

        CancellationToken cancellationToken = default)

    {

        if (!settings.IsInboundConfigured)

        {

            return;

        }



        await InboundEmailClient.ProcessUnreadAsync(
            settings,
            async (email, messageCancellationToken) =>
            {

            if (email.MessageId.IsNullOrWhiteSpace() || email.FromAddress.IsNullOrWhiteSpace())

            {

                throw new InvalidOperationException(
                    "Inbound email is missing the required Message-Id or sender address.");

            }



            var match = await ThreadResolver.ResolveOwnerAsync(

                tenantId,

                email.MessageId,

                email.InReplyTo,

                email.References,

                messageCancellationToken);

            var owningTenantId = match.FoundExisting ? match.OwningTenantId : tenantId;

            if (CurrentTenant != null &&

                !InboundReplyOwnership.MayOpenSessionHere(tenantId, owningTenantId))

            {

                using (CurrentTenant.Change(owningTenantId))

                {

                    await IngestAsync(email, match.ExternalThreadId);

                }

            }

            else

            {

                await IngestAsync(email, match.ExternalThreadId);

            }



            async Task IngestAsync(InboundEmailMessage emailMessage, string externalThreadId)

            {

            await InboundMessageIngestor.IngestAsync(new IngestInboundChannelMessageInput

            {

                ConnectorName = ChannelNames.Email,

                ExternalThreadId = externalThreadId,

                ExternalMessageId = email.MessageId,

                InReplyToExternalMessageId = email.InReplyTo,

                Title = email.Subject,

                AccessMode = AccessMode.PublicAnonymous,

                ConversationKind = ConversationKind.Email,

                Body = email.Body,

                ExternalParticipantAddress = email.FromAddress,

                ExternalParticipantName = email.FromName,

                Sender = new ChannelInboundSenderInput

                {

                    AnonymousVisitorId = email.FromAddress,

                    SenderKind = ChatMessageSenderKind.Visitor,

                    DisplayName = email.FromName ?? email.FromAddress

                }

            });

            }

            },
            cancellationToken);

    }

}

