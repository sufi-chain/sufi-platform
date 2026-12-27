using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.SufiWorks.Data;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

public class TicketFileReuseTests
{
    [Fact]
    public async Task AttachExisting_links_a_project_file_without_uploading_bytes()
    {
        var fixture = new ReuseFixture();

        var result = await fixture.Service.AttachExistingAsync(new TicketFileAttachExistingInput
        {
            TicketId = fixture.Ticket.Id,
            CommentId = fixture.Comment.Id,
            FileId = fixture.ProjectFileId
        });

        result.FileId.ShouldBe(fixture.ProjectFileId);
        fixture.Comment.Attachments.ShouldContain(attachment => attachment.FileId == fixture.ProjectFileId);
        await fixture.Files.DidNotReceive().UploadAsync(Arg.Any<FileUploadRequest>());
        await fixture.Files.DidNotReceive().GetContentAsync(Arg.Any<Guid>());

        var again = await fixture.Service.AttachExistingAsync(new TicketFileAttachExistingInput
        {
            TicketId = fixture.Ticket.Id,
            CommentId = fixture.Comment.Id,
            FileId = fixture.ProjectFileId
        });
        again.FileId.ShouldBe(fixture.ProjectFileId);
        fixture.Comment.Attachments.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Get_finds_the_ticket_from_the_reused_project_file()
    {
        var fixture = new ReuseFixture();
        await fixture.Service.AttachExistingAsync(new TicketFileAttachExistingInput
        {
            TicketId = fixture.Ticket.Id,
            CommentId = fixture.Comment.Id,
            FileId = fixture.ProjectFileId
        });
        fixture.Tickets.FindByAttachmentFileIdAsync(fixture.ProjectFileId, true, Arg.Any<CancellationToken>())
            .Returns(fixture.Ticket);

        var result = await fixture.Service.GetAsync(fixture.ProjectFileId);

        result.FileId.ShouldBe(fixture.ProjectFileId);
        result.FileName.ShouldBe("proof.txt");
    }

    [Fact]
    public async Task Delete_unlinks_a_reused_project_file_and_keeps_the_blob()
    {
        var fixture = new ReuseFixture();
        await fixture.Service.AttachExistingAsync(new TicketFileAttachExistingInput
        {
            TicketId = fixture.Ticket.Id,
            CommentId = fixture.Comment.Id,
            FileId = fixture.ProjectFileId
        });

        await fixture.Service.DeleteAsync(fixture.Ticket.Id, fixture.Comment.Id, fixture.ProjectFileId);

        fixture.Comment.Attachments.ShouldBeEmpty();
        await fixture.Files.DidNotReceive().DeleteAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Delete_still_removes_a_ticket_owned_pending_file()
    {
        var fixture = new ReuseFixture();
        fixture.Files.GetAsync(fixture.PendingFileId).Returns(fixture.PendingFile);
        fixture.Comment.AddAttachment(
            fixture.PendingFileId,
            "pending.txt",
            5,
            "text/plain",
            DateTime.UtcNow,
            TicketingConsts.DefaultMaxCommentAttachmentCount);

        await fixture.Service.DeleteAsync(fixture.Ticket.Id, fixture.Comment.Id, fixture.PendingFileId);

        await fixture.Files.Received(1).DeleteAsync(fixture.PendingFileId);
    }

    [Fact]
    public async Task AttachExisting_refuses_a_public_HelpDesk_file()
    {
        var fixture = new ReuseFixture();
        var publicFileId = Guid.NewGuid();
        fixture.Files.GetAsync(publicFileId).Returns(new FileReferenceDto
        {
            Id = publicFileId,
            FileName = "public.txt",
            MimeType = "text/plain",
            SizeInBytes = 4,
            StructureKey = HelpDeskConsts.AttachmentStructureKey,
            EntityType = HelpDeskConsts.ProjectAttachmentEntityType,
            EntityId = fixture.Ticket.ProjectId
        });

        var error = await Should.ThrowAsync<BusinessException>(() => fixture.Service.AttachExistingAsync(
            new TicketFileAttachExistingInput
            {
                TicketId = fixture.Ticket.Id,
                CommentId = fixture.Comment.Id,
                FileId = publicFileId
            }));

        error.Code.ShouldBe(TicketingErrorCodes.CommentAttachmentNotFound);
        fixture.Comment.Attachments.ShouldBeEmpty();
    }

    [Fact]
    public async Task Get_refuses_a_project_file_that_is_not_attached_to_a_ticket()
    {
        var fixture = new ReuseFixture();
        fixture.Tickets.FindByAttachmentFileIdAsync(fixture.ProjectFileId, true, Arg.Any<CancellationToken>())
            .Returns((Ticket?)null);

        var error = await Should.ThrowAsync<BusinessException>(() => fixture.Service.GetAsync(fixture.ProjectFileId));

        error.Code.ShouldBe(TicketingErrorCodes.CommentAttachmentNotFound);
    }

    private sealed class ReuseFixture
    {
        public Ticket Ticket { get; }
        public TicketComment Comment { get; }
        public Guid ProjectFileId { get; } = Guid.NewGuid();
        public Guid PendingFileId { get; } = Guid.NewGuid();
        public FileReferenceDto PendingFile { get; }
        public IFileStorageIntegrationService Files { get; } = Substitute.For<IFileStorageIntegrationService>();
        public ITicketRepository Tickets { get; } = Substitute.For<ITicketRepository>();
        public TicketFileAppService Service { get; }

        public ReuseFixture()
        {
            var staffId = Guid.NewGuid();
            var projectId = Guid.NewGuid();
            Ticket = new Ticket(
                Guid.NewGuid(),
                "T-40",
                "Reuse project file",
                "Keep one blob",
                TicketPriority.Normal,
                Guid.NewGuid(),
                requesterContact: "owner@offline.test",
                tenantId: Guid.NewGuid(),
                workflow: DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid),
                projectId: projectId);
            Comment = Ticket.AddComment(
                Guid.NewGuid(),
                HelpDeskMessageSenderKind.InternalNote,
                "File attached for owner review.",
                isInternalNote: true,
                DateTime.UtcNow,
                staffId);

            PendingFile = new FileReferenceDto
            {
                Id = PendingFileId,
                FileName = "pending.txt",
                MimeType = "text/plain",
                SizeInBytes = 5,
                StructureKey = TicketingConsts.TicketCommentAttachmentStructureKey,
                EntityType = TicketingConsts.TicketCommentAttachmentEntityType,
                EntityId = Ticket.Id
            };

            Tickets.FindAsync(Ticket.Id, true, Arg.Any<CancellationToken>()).Returns(Ticket);
            Tickets.UpdateAsync(Ticket, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(Ticket);
            Files.GetAsync(ProjectFileId).Returns(new FileReferenceDto
            {
                Id = ProjectFileId,
                FileName = "proof.txt",
                MimeType = "text/plain",
                SizeInBytes = 5,
                StructureKey = TicketingConsts.TicketCommentAttachmentStructureKey,
                EntityType = TicketingConsts.ProjectAttachmentEntityType,
                EntityId = projectId
            });
            Files.GetAccessTokenAsync(Arg.Any<Guid>()).Returns("token");

            var structures = Substitute.For<HelpDeskAttachmentStructureEnsurer>(
                Substitute.For<IFileStructureRepository>(),
                Substitute.For<IGuidGenerator>(),
                Microsoft.Extensions.Options.Options.Create(new FileManagerOptions()),
                NullLogger<HelpDeskAttachmentStructureEnsurer>.Instance);

            Service = new StaffTicketFileAppService(Tickets, Files, structures);
            var user = Substitute.For<ICurrentUser>();
            user.Id.Returns(staffId);
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(DateTime.UtcNow);
            var services = new ServiceCollection();
            services.AddSingleton(user);
            services.AddSingleton(clock);
            Service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        }
    }

    private sealed class StaffTicketFileAppService : TicketFileAppService
    {
        public StaffTicketFileAppService(
            ITicketRepository ticketRepository,
            IFileStorageIntegrationService fileStorageIntegrationService,
            HelpDeskAttachmentStructureEnsurer attachmentStructure)
            : base(ticketRepository, fileStorageIntegrationService, attachmentStructure)
        {
        }

        protected override Task<bool> HasPermissionAsync(string permission)
        {
            return Task.FromResult(
                permission == TicketingPermissions.Comments.ManageAttachments
                || permission == TicketingPermissions.Comments.Default);
        }
    }
}
