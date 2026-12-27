using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.SufiWorks.Data;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

public class TicketPortalAttachmentReplyTests
{
    [Fact]
    public async Task Reply_uses_the_tenant_file_and_ignores_client_metadata()
    {
        var fileId = Guid.NewGuid();
        var harness = new ReplyHarness();
        harness.Store.GetAsync(fileId).Returns(new FileReferenceDto
        {
            Id = fileId,
            FileName = "pixel.webp",
            MimeType = "image/webp",
            SizeInBytes = 106,
            StructureKey = TicketingConsts.TicketCommentAttachmentStructureKey,
            EntityId = harness.Ticket.Id,
            TenantId = harness.Ticket.TenantId
        });

        var comment = await harness.Service.ReplyAsync(harness.Ticket.Id, new AddCommentInput
        {
            Body = "attached",
            AttachmentFileIds = [fileId],
            KnownAttachments =
            [
                new TicketPendingAttachmentDto
                {
                    FileId = fileId,
                    FileName = "evil.exe",
                    MimeType = "application/octet-stream",
                    FileSize = 1
                }
            ]
        });

        comment.Attachments.Count.ShouldBe(1);
        comment.Attachments[0].FileName.ShouldBe("pixel.webp");
        comment.Attachments[0].MimeType.ShouldBe("image/webp");
        comment.Attachments[0].FileSize.ShouldBe(106);
        await harness.Ambient.DidNotReceive().GetAsync(Arg.Any<Guid>());
        await harness.Store.Received(1).GetAsync(fileId);
    }

    [Fact]
    public async Task Reply_rejects_a_file_the_tenant_store_does_not_have()
    {
        var fileId = Guid.NewGuid();
        var harness = new ReplyHarness();
        harness.Store.GetAsync(fileId).Returns<FileReferenceDto>(_ =>
            throw new EntityNotFoundException(typeof(object), fileId));

        var error = await Should.ThrowAsync<BusinessException>(() =>
            harness.Service.ReplyAsync(harness.Ticket.Id, new AddCommentInput
            {
                Body = "attached",
                AttachmentFileIds = [fileId],
                KnownAttachments =
                [
                    new TicketPendingAttachmentDto
                    {
                        FileId = fileId,
                        FileName = "evil.exe",
                        MimeType = "application/octet-stream",
                        FileSize = 1
                    }
                ]
            }));

        error.Code.ShouldBe(TicketingErrorCodes.CommentAttachmentNotFound);
        harness.Ticket.Comments.SelectMany(comment => comment.Attachments).ShouldBeEmpty();
    }

    [Fact]
    public async Task GetMy_hides_an_internal_note_from_the_requester()
    {
        var harness = new ReplyHarness();
        harness.Ticket.AddComment(
            Guid.NewGuid(),
            HelpDeskMessageSenderKind.Operator,
            "public reply for the visitor",
            isInternalNote: false,
            occurredAt: new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc));
        harness.Ticket.AddComment(
            Guid.NewGuid(),
            HelpDeskMessageSenderKind.InternalNote,
            "agent-only-note-hdt17",
            isInternalNote: true,
            occurredAt: new DateTime(2026, 11, 15, 0, 1, 0, DateTimeKind.Utc));

        var dto = await harness.Service.GetMyAsync(harness.Ticket.Id);

        dto.Comments.Select(comment => comment.Body).ShouldBe(new[] { "public reply for the visitor" });
        dto.Comments.ShouldAllBe(comment => !comment.IsInternalNote);
    }

    [Fact]
    public async Task A_new_ticket_keeps_both_portal_attachments()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var harness = new ReplyHarness();
        harness.Store.GetAsync(firstId).Returns(TenantFile(harness, firstId, "pixel.webp", 106));
        harness.Store.GetAsync(secondId).Returns(TenantFile(harness, secondId, "second.webp", 212));

        var comment = await harness.Service.ReplyAsync(harness.Ticket.Id, new AddCommentInput
        {
            Body = "two files on the new ticket",
            AttachmentFileIds = [firstId, secondId],
            KnownAttachments =
            [
                ClientFile(firstId, "evil-one.exe", 1),
                ClientFile(secondId, "evil-two.exe", 2)
            ]
        });

        comment.Attachments.Select(attachment => attachment.FileName).ShouldBe(new[] { "pixel.webp", "second.webp" });
        comment.Attachments.Select(attachment => attachment.FileSize).ShouldBe(new[] { 106L, 212L });
        comment.Attachments.ShouldAllBe(attachment => attachment.MimeType == "image/webp");

        var mine = await harness.Service.GetMyAsync(harness.Ticket.Id);
        mine.Comments.Single().Attachments.Select(attachment => attachment.FileName)
            .ShouldBe(new[] { "pixel.webp", "second.webp" });
    }

    [Fact]
    public async Task Creating_a_ticket_with_two_attachments_keeps_both_links()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var harness = new ReplyHarness(new ScriptedAttachmentStore(
            new FileReferenceDto
            {
                Id = firstId,
                FileName = "pixel.webp",
                MimeType = "image/webp",
                SizeInBytes = 106,
                StructureKey = TicketingConsts.TicketCommentAttachmentStructureKey
            },
            new FileReferenceDto
            {
                Id = secondId,
                FileName = "second.webp",
                MimeType = "image/webp",
                SizeInBytes = 212,
                StructureKey = TicketingConsts.TicketCommentAttachmentStructureKey
            }));

        var created = await harness.Service.CreateAsync(new CreateMyTicketInput
        {
            Subject = "QA B31 1111",
            Description = "Portal attachment",
            Attachments =
            [
                new CreateMyTicketAttachmentInput
                {
                    FileName = "evil-one.exe",
                    MimeType = "application/octet-stream",
                    Content = [1, 2, 3]
                },
                new CreateMyTicketAttachmentInput
                {
                    FileName = "second.png",
                    MimeType = "image/png",
                    Content = [4, 5, 6]
                }
            ]
        });

        created.Number.ShouldBe("HD-23");
        var attachments = created.Comments.Single().Attachments;
        attachments.Select(attachment => attachment.FileName).ShouldBe(new[] { "pixel.webp", "second.webp" });
        attachments.Select(attachment => attachment.FileSize).ShouldBe(new[] { 106L, 212L });
        attachments.ShouldAllBe(attachment =>
            attachment.Url != null &&
            attachment.Url.Contains(attachment.FileId.ToString(), StringComparison.Ordinal));
        await harness.Tickets.Received(1).InsertAsync(
            Arg.Is<Ticket>(ticket => ticket.Comments.Single().Attachments.Count == 2),
            true,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_failed_second_attachment_does_not_save_the_ticket()
    {
        var harness = new ReplyHarness(new ScriptedAttachmentStore(new InvalidOperationException("blob container")));

        var error = await Should.ThrowAsync<BusinessException>(() =>
            harness.Service.CreateAsync(new CreateMyTicketInput
            {
                Subject = "QA B31 1111",
                Description = "Portal attachment",
                Attachments =
                [
                    new CreateMyTicketAttachmentInput
                    {
                        FileName = "one.png",
                        MimeType = "image/png",
                        Content = [1]
                    },
                    new CreateMyTicketAttachmentInput
                    {
                        FileName = "two.png",
                        MimeType = "image/png",
                        Content = [2]
                    }
                ]
            }));

        error.Code.ShouldBe(TicketingErrorCodes.AttachmentsNotSaved);
        error.InnerException.ShouldBeOfType<InvalidOperationException>();
        await harness.Tickets.DidNotReceive().InsertAsync(
            Arg.Any<Ticket>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_rejected_create_attachment_stays_a_validation_error_and_saves_no_ticket()
    {
        var harness = new ReplyHarness(new ScriptedAttachmentStore(
            new BusinessException(TicketingErrorCodes.AttachmentTypeNotAllowed)));

        var error = await Should.ThrowAsync<BusinessException>(() =>
            harness.Service.CreateAsync(new CreateMyTicketInput
            {
                Subject = "QA B31 1111",
                Description = "Portal attachment",
                Attachments =
                [
                    new CreateMyTicketAttachmentInput
                    {
                        FileName = "notes.txt",
                        MimeType = "text/plain",
                        Content = [1]
                    }
                ]
            }));

        error.Code.ShouldBe(TicketingErrorCodes.AttachmentTypeNotAllowed);
        await harness.Tickets.DidNotReceive().InsertAsync(
            Arg.Any<Ticket>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TicketAttachment_RequesterPortal_CanOpen_WithTokenUrl()
    {
        var harness = new ReplyHarness();
        var fileId = Guid.NewGuid();
        harness.Ticket.AddComment(
            Guid.NewGuid(),
            HelpDeskMessageSenderKind.Visitor,
            "see the file",
            isInternalNote: false,
            occurredAt: new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc));
        harness.Ticket.Comments.Single().AddAttachment(
            fileId,
            "secret.pdf",
            12,
            "application/pdf",
            new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc),
            TicketingConsts.DefaultMaxCommentAttachmentCount);

        var dto = await harness.Service.GetMyAsync(harness.Ticket.Id);

        dto.Comments.Single().Attachments.Single().Url.ShouldBe(TicketAttachmentLink.WithToken(fileId, "token"));
    }

    [Fact]
    public async Task TicketAttachment_OtherCustomer_Forbidden()
    {
        var harness = new ReplyHarness(callerOwnsTicket: false);

        var error = await Should.ThrowAsync<BusinessException>(() => harness.Service.GetMyAsync(harness.Ticket.Id));

        error.Code.ShouldBe(TicketingErrorCodes.TicketNotFound);
    }

    private static FileReferenceDto TenantFile(ReplyHarness harness, Guid fileId, string name, long size)
    {
        return new FileReferenceDto
        {
            Id = fileId,
            FileName = name,
            MimeType = "image/webp",
            SizeInBytes = size,
            StructureKey = TicketingConsts.TicketCommentAttachmentStructureKey,
            EntityId = harness.Ticket.Id,
            TenantId = harness.Ticket.TenantId
        };
    }

    private static TicketPendingAttachmentDto ClientFile(Guid fileId, string name, long size)
    {
        return new TicketPendingAttachmentDto
        {
            FileId = fileId,
            FileName = name,
            MimeType = "application/octet-stream",
            FileSize = size
        };
    }

    private sealed class ReplyHarness
    {
        public Ticket Ticket { get; }
        public ITicketRepository Tickets { get; }
        public IFileStorageIntegrationService Store { get; } = Substitute.For<IFileStorageIntegrationService>();
        public IFileStorageIntegrationService Ambient { get; } = Substitute.For<IFileStorageIntegrationService>();
        public TicketPortalAppService Service { get; }

        public ReplyHarness(TicketCreateAttachmentStore? attachments = null, bool callerOwnsTicket = true)
        {
            var requesterId = Guid.NewGuid();
            var callerId = callerOwnsTicket ? requesterId : Guid.NewGuid();
            var tenantId = Guid.NewGuid();
            Ticket = new Ticket(
                Guid.NewGuid(),
                "T-29",
                "QA B31 1111",
                "Portal attachment",
                TicketPriority.Normal,
                requesterId,
                requesterContact: "portal.user@offline.test",
                tenantId: tenantId,
                workflow: DefaultServiceWorkflowFactory.Create(tenantId, Guid.NewGuid));

            Tickets = Substitute.For<ITicketRepository>();
            Tickets.FindAsync(Ticket.Id, true, Arg.Any<CancellationToken>()).Returns(Ticket);
            Tickets.UpdateAsync(Ticket, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(Ticket);
            Ticket? created = null;
            Tickets.InsertAsync(Arg.Any<Ticket>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    created = call.Arg<Ticket>();
                    return created;
                });
            Tickets.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(_ => created ?? Ticket);

            var user = Substitute.For<ICurrentUser>();
            user.Id.Returns(callerId);
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(new DateTime(2026, 11, 11, 0, 0, 0, DateTimeKind.Utc));
            var guids = Substitute.For<IGuidGenerator>();
            guids.Create().Returns(_ => Guid.NewGuid());
            var tenant = Substitute.For<ICurrentTenant>();
            tenant.Id.Returns(tenantId);
            tenant.Name.Returns("offline");
            tenant.Change(Arg.Any<Guid?>(), Arg.Any<string?>()).Returns(Substitute.For<IDisposable>());

            var uow = Substitute.For<IUnitOfWork>();
            uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
            uow.CompleteAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
            var uows = Substitute.For<IUnitOfWorkManager>();
            uows.Current.Returns(uow);
            uows.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(uow);

            Ambient.GetAccessTokenAsync(Arg.Any<Guid>()).Returns("token");
            Store.GetAccessTokenAsync(Arg.Any<Guid>()).Returns("token");

            var orchestrator = Substitute.For<ITicketAutomationOrchestrator>();
            var numbers = Substitute.For<ITicketNumberGenerator>();
            numbers.GenerateAsync(Arg.Any<CancellationToken>()).Returns("HD-23");
            var manager = new TicketManager(numbers);
            var workflows = Substitute.For<ITicketWorkflowRepository>();
            workflows.FindDefaultForProjectAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns((TicketWorkflow?)null);
            workflows.FindDefaultTemplateAsync(Arg.Any<CancellationToken>())
                .Returns((TicketWorkflow?)null);
            workflows.InsertAsync(Arg.Any<TicketWorkflow>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<TicketWorkflow>());

            var services = new ServiceCollection();
            services.AddSingleton(workflows);
            services.AddSingleton(user);
            services.AddSingleton(clock);
            services.AddSingleton(guids);
            services.AddSingleton(tenant);
            services.AddSingleton(uows);
            services.AddScoped<IFileStorageIntegrationService>(_ => Store);
            var provider = services.BuildServiceProvider();
            manager.LazyServiceProvider = new AbpLazyServiceProvider(provider);

            Service = new TicketPortalAppService(
                Tickets,
                manager,
                orchestrator,
                uows,
                Ambient,
                IdleIntake(user),
                attachments ?? IdleStore());
            Service.LazyServiceProvider = new AbpLazyServiceProvider(provider);
        }
    }

    private static TicketCreateAttachmentStore IdleStore()
        => new ScriptedAttachmentStore();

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

    private sealed class ScriptedAttachmentStore : TicketCreateAttachmentStore
    {
        private readonly FileReferenceDto[] _files;
        private readonly Exception? _error;

        public ScriptedAttachmentStore(params FileReferenceDto[] files)
            : this(files, error: null)
        {
        }

        public ScriptedAttachmentStore(Exception error)
            : this([], error)
        {
        }

        private ScriptedAttachmentStore(FileReferenceDto[] files, Exception? error)
            : base(
                Substitute.For<IFileStorageIntegrationService>(),
                Substitute.For<HelpDeskAttachmentStructureEnsurer>(
                    Substitute.For<IFileStructureRepository>(),
                    Substitute.For<IGuidGenerator>(),
                    Microsoft.Extensions.Options.Options.Create(new FileManagerOptions()),
                    NullLogger<HelpDeskAttachmentStructureEnsurer>.Instance),
                Substitute.For<IFileItemRepository>(),
                Microsoft.Extensions.Options.Options.Create(new FileManagerOptions()))
        {
            _files = files;
            _error = error;
        }

        public override Task<IReadOnlyList<FileReferenceDto>> SaveAsync(
            Guid ticketId,
            IReadOnlyList<CreateMyTicketAttachmentInput>? attachments,
            CancellationToken cancellationToken = default)
        {
            if (_error != null)
            {
                return Task.FromException<IReadOnlyList<FileReferenceDto>>(_error);
            }

            return Task.FromResult<IReadOnlyList<FileReferenceDto>>(_files);
        }
    }
}
