using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Email;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(ITicketEmailIntake))]
public class TicketEmailIntake : ITicketEmailIntake, ITransientDependency
{
    protected TicketManager TicketManager { get; }
    protected ITicketRepository TicketRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected IClock Clock { get; }

    public TicketEmailIntake(
        TicketManager ticketManager,
        ITicketRepository ticketRepository,
        IGuidGenerator guidGenerator,
        IClock clock)
    {
        TicketManager = ticketManager;
        TicketRepository = ticketRepository;
        GuidGenerator = guidGenerator;
        Clock = clock;
    }

    public virtual async Task IngestAsync(TicketEmailInboundMessage message, CancellationToken cancellationToken = default)
    {
        var lookup = TicketEmailThread.LookupIds(message.MessageId, message.InReplyTo, message.References);
        var tickets = await TicketRepository.GetListAsync(cancellationToken: cancellationToken);
        var existing = tickets.FirstOrDefault(ticket =>
            TicketEmailThread.SharesAny(ticket.GetProperty<string>(TicketEmailThread.MessageIdsKey), lookup));
        if (existing != null)
        {
            var stored = existing.GetProperty<string>(TicketEmailThread.MessageIdsKey);
            if (TicketEmailThread.ContainsMessage(stored, message.MessageId))
            {
                return;
            }

            existing.AddComment(
                GuidGenerator.Create(),
                HelpDeskMessageSenderKind.Visitor,
                message.Body ?? string.Empty,
                isInternalNote: false,
                Clock.Now);
            existing.SetProperty(
                TicketEmailThread.MessageIdsKey,
                TicketEmailThread.Append(stored, message.MessageId));
            await TicketRepository.UpdateAsync(existing, autoSave: true, cancellationToken: cancellationToken);
            return;
        }

        var subject = string.IsNullOrWhiteSpace(message.Subject)
            ? message.FromAddress
            : message.Subject.Trim();
        var description = message.Body ?? string.Empty;
        var contact = string.IsNullOrWhiteSpace(message.FromName)
            ? message.FromAddress
            : $"{message.FromName} <{message.FromAddress}>";

        var ticket = await TicketManager.CreateAsync(
            subject,
            description,
            TicketPriority.Normal,
            requesterUserId: null,
            requesterContact: contact,
            projectId: message.ProjectId,
            categoryId: null,
            primaryChatSessionId: null,
            channelOrigin: TicketChannelOrigin.Email,
            cancellationToken: cancellationToken);

        ticket.SetProperty(TicketEmailThread.MessageIdsKey, string.Join(' ', lookup));
        await TicketRepository.InsertAsync(ticket, autoSave: true, cancellationToken: cancellationToken);
    }
}
