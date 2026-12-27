using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.SufiWorks.Data;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;
using MsOptions = Microsoft.Extensions.Options.Options;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// FIN-48. The stored paid/refunded marker is readable on the ticket DTOs.
/// The invoice id and external reference stay off the DTO.
/// </summary>
public class TicketPaymentStateTests
{
    [Fact]
    public async Task GetAsync_PaidTicket_ReturnsPaymentStatePaid()
    {
        var invoiceId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var ticket = PaidTicket(invoiceId);
        var app = Admin(ticket);

        var dto = await app.GetAsync(ticket.Id);

        dto.PaymentState.ShouldBe(TicketPaymentStates.Paid);
        JsonSerializer.Serialize(dto).ShouldNotContain(invoiceId.ToString());
    }

    [Fact]
    public async Task GetAsync_RefundedTicket_ReturnsPaymentStateRefunded()
    {
        var ticket = RefundedTicket();
        var app = Admin(ticket);

        var dto = await app.GetAsync(ticket.Id);

        dto.PaymentState.ShouldBe(TicketPaymentStates.Refunded);
    }

    [Fact]
    public async Task GetAsync_UnpaidTicket_PaymentStateNull()
    {
        var ticket = NewTicket(Guid.NewGuid(), Guid.NewGuid());
        var app = Admin(ticket);

        var dto = await app.GetAsync(ticket.Id);

        dto.PaymentState.ShouldBeNull();
    }

    [Fact]
    public async Task GetList_PaidTicket_RowHasPaymentState()
    {
        var ticket = PaidTicket(Guid.Parse("22222222-2222-2222-2222-222222222222"));
        var app = Admin(ticket, list: true);

        var page = await app.GetListAsync(new GetTicketsInput());

        page.Items.Single().PaymentState.ShouldBe(TicketPaymentStates.Paid);
    }

    [Fact]
    public async Task PortalDto_DoesNotExposeInvoiceReference()
    {
        var invoiceId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var requesterId = Guid.NewGuid();
        var ticket = PaidTicket(invoiceId, requesterId);
        var portal = Portal(requesterId, ticket);

        var dto = await portal.GetMyAsync(ticket.Id);

        dto.PaymentState.ShouldBe(TicketPaymentStates.Paid);
        typeof(TicketDto).GetProperty("InvoiceId").ShouldBeNull();
        typeof(TicketDto).GetProperty("ExternalReference").ShouldBeNull();
        typeof(TicketListDto).GetProperty("InvoiceId").ShouldBeNull();
        var json = JsonSerializer.Serialize(dto);
        json.ShouldNotContain(invoiceId.ToString());
        json.ShouldNotContain("HelpDesk:Ticket:");
    }

    private static Ticket PaidTicket(Guid invoiceId, Guid? requesterId = null)
    {
        var ticket = NewTicket(Guid.NewGuid(), requesterId ?? Guid.NewGuid());
        ticket.TryMarkInvoicePaid(
            invoiceId,
            "HelpDesk:Ticket:" + ticket.Id.ToString("D"),
            10m,
            "IRR",
            new DateTime(2026, 11, 27, 13, 39, 0, DateTimeKind.Utc),
            Guid.Parse("44444444-4444-4444-4444-444444444444")).ShouldBeTrue();
        return ticket;
    }

    private static Ticket RefundedTicket()
    {
        var invoiceId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var paymentId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        var ticket = NewTicket(Guid.NewGuid(), Guid.NewGuid());
        var reference = "HelpDesk:Ticket:" + ticket.Id.ToString("D");
        ticket.TryMarkInvoicePaid(invoiceId, reference, 10m, "IRR", DateTime.UtcNow, paymentId).ShouldBeTrue();
        ticket.TryMarkInvoiceRefunded(invoiceId, reference, paymentId, "IRR", 10m, DateTime.UtcNow).ShouldBeTrue();
        return ticket;
    }

    private static IIdentityUserRepository Users()
    {
        var users = Substitute.For<IIdentityUserRepository>();
        users.GetListByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([]);
        return users;
    }

    private static Ticket NewTicket(Guid id, Guid requesterId) =>
        new(id, "HD-20", "Printer is down", "It stopped this morning", TicketPriority.Normal, requesterId, null, null, DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));

    private static TicketAppService Admin(Ticket ticket, bool list = false)
    {
        var repository = Substitute.For<ITicketRepository>();
        repository.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(ticket);
        if (list)
        {
            repository.GetCountByQueueAsync().ReturnsForAnyArgs(1L);
            repository.GetPagedListByQueueAsync().ReturnsForAnyArgs(new List<Ticket> { ticket });
        }

        var app = new TicketAppService(
            repository,
            new TicketManager(Substitute.For<ITicketNumberGenerator>()),
            Substitute.For<ITicketAutomationOrchestrator>(),
            Substitute.For<IPresenceService>(),
            Substitute.For<IUnitOfWorkManager>(),
            Users(),
            IdleIntake(Substitute.For<ICurrentUser>()));
        var services = new ServiceCollection();
        TicketIssueServiceStubs.Add(services, repository);
        app.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return app;
    }

    private static TicketPortalAppService Portal(Guid requesterId, Ticket ticket)
    {
        var repository = Substitute.For<ITicketRepository>();
        repository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(ticket);
        var user = Substitute.For<ICurrentUser>();
        user.Id.Returns(requesterId);
        user.IsAuthenticated.Returns(true);
        var portal = new TicketPortalAppService(
            repository,
            new TicketManager(Substitute.For<ITicketNumberGenerator>()),
            Substitute.For<ITicketAutomationOrchestrator>(),
            Substitute.For<IUnitOfWorkManager>(),
            Substitute.For<IFileStorageIntegrationService>(),
            IdleIntake(user),
            IdleStore());
        var services = new ServiceCollection();
        services.AddSingleton(user);
        portal.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return portal;
    }

    private static TicketIntakeAttacher IdleIntake(ICurrentUser user)
    {
        var catalog = Substitute.For<TicketIntakeCatalog>(
            Substitute.For<IFeatureChecker>(),
            Substitute.For<IRepository<HelpDeskProject, Guid>>(),
            Substitute.For<IRepository<TicketIntakeProfile, Guid>>(),
            Substitute.For<IRepository<TicketIntakeCategory, Guid>>(),
            Substitute.For<IRepository<TicketIntakeFormBinding, Guid>>(),
            Substitute.For<IOrganizationUnitRepository>());
        return new TicketIntakeAttacher(
            catalog,
            Substitute.For<IRepository<TicketIntakeDraft, Guid>>(),
            user);
    }

    private static TicketCreateAttachmentStore IdleStore() =>
        new(
            Substitute.For<IFileStorageIntegrationService>(),
            Substitute.For<HelpDeskAttachmentStructureEnsurer>(
                Substitute.For<IFileStructureRepository>(),
                Substitute.For<IGuidGenerator>(),
                MsOptions.Create(new FileManagerOptions()),
                Microsoft.Extensions.Logging.Abstractions.NullLogger<HelpDeskAttachmentStructureEnsurer>.Instance),
            Substitute.For<IFileItemRepository>(),
            MsOptions.Create(new FileManagerOptions()));
}
