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
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Users;
using Xunit;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

public class TicketAttachmentUploadTests
{
    [Fact]
    public async Task Structure_ensurer_inserts_HelpDeskAttachments_once()
    {
        var options = new FileManagerOptions();
        var repository = Substitute.For<IFileStructureRepository>();
        var inserted = false;
        FileStructure? stored = null;
        repository.FindByKeyAsync(HelpDeskConsts.AttachmentStructureKey, Arg.Any<CancellationToken>())
            .Returns(_ => stored);
        repository.InsertAsync(Arg.Any<FileStructure>(), true, Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                inserted = true;
                stored = call.Arg<FileStructure>();
                return stored;
            });

        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
        var ensurer = new HelpDeskAttachmentStructureEnsurer(
            repository,
            guids,
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<HelpDeskAttachmentStructureEnsurer>.Instance);

        await ensurer.EnsureAsync();
        await ensurer.EnsureAsync();

        inserted.ShouldBeTrue();
        stored.ShouldNotBeNull();
        stored!.Key.ShouldBe(HelpDeskConsts.AttachmentStructureKey);
        stored.AllowedExtensions.ShouldContain("png");
        stored.AllowedExtensions.ShouldContain("txt");
        stored.MaxFileSize.ShouldBe(HelpDeskAttachmentStructureDefinition.MaxAttachmentBytes);
        await repository.Received(1).InsertAsync(
            Arg.Any<FileStructure>(),
            true,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Structure_ensurer_does_not_insert_when_the_structure_exists()
    {
        var options = new FileManagerOptions();
        HelpDeskAttachmentStructureDefinition.Apply(options);
        var existing = HelpDeskAttachmentStructureDefinition.CreateEntity(Guid.NewGuid(), options.Structures[0]);
        var repository = Substitute.For<IFileStructureRepository>();
        repository.FindByKeyAsync(HelpDeskConsts.AttachmentStructureKey, Arg.Any<CancellationToken>())
            .Returns(existing);
        var ensurer = new HelpDeskAttachmentStructureEnsurer(
            repository,
            Substitute.For<IGuidGenerator>(),
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<HelpDeskAttachmentStructureEnsurer>.Instance);

        await ensurer.EnsureAsync();

        await repository.DidNotReceive().InsertAsync(
            Arg.Any<FileStructure>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Text_file_with_a_generic_browser_type_is_accepted_as_text_plain()
    {
        TicketAttachmentTypePolicy.RequireMime("notes.txt", "application/octet-stream").ShouldBe("text/plain");
        TicketAttachmentTypePolicy.RequireMime("notes.txt", "text/plain;charset=UTF-8").ShouldBe("text/plain");
        TicketAttachmentTypePolicy.RequireMime("pixel.png", "image/png").ShouldBe("image/png");
    }

    [Fact]
    public void Executable_attachment_is_rejected()
    {
        var error = Should.Throw<BusinessException>(() =>
            TicketAttachmentTypePolicy.RequireMime("payload.exe", "application/octet-stream"));

        error.Code.ShouldBe(TicketingErrorCodes.AttachmentTypeNotAllowed);
    }

    [Fact]
    public async Task Portal_owner_without_file_manager_permission_can_upload_a_png()
    {
        var fixture = new UploadFixture(isRequester: true);

        var result = await fixture.Service.UploadPendingAsync(new TicketComposerUploadInput
        {
            TicketId = fixture.Ticket.Id,
            FileName = "pixel.png",
            MimeType = "image/png",
            Content = [1, 2, 3]
        });

        result.FileName.ShouldBe("pixel.png");
        await fixture.Files.Received(1).UploadAsync(Arg.Is<FileUploadRequest>(request =>
            request.FileName == "pixel.png" &&
            request.MimeType == "image/png" &&
            request.StructureKey == HelpDeskConsts.TicketAttachmentStructureKey));
        await fixture.Structures.Received(1).EnsureTicketAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Portal_owner_can_upload_when_project_scope_excludes_the_ticket()
    {
        var fixture = new UploadFixture(isRequester: true, restrictProjects: true);

        var result = await fixture.Service.UploadPendingAsync(new TicketComposerUploadInput
        {
            TicketId = fixture.Ticket.Id,
            FileName = "pixel.png",
            MimeType = "image/png",
            Content = [1, 2, 3]
        });

        result.FileName.ShouldBe("pixel.png");
        await fixture.Files.Received(1).UploadAsync(Arg.Any<FileUploadRequest>());
    }

    [Fact]
    public async Task Non_owner_is_denied_when_project_scope_excludes_the_ticket()
    {
        var fixture = new UploadFixture(isRequester: false, restrictProjects: true);

        var error = await Should.ThrowAsync<AbpAuthorizationException>(() =>
            fixture.Service.UploadPendingAsync(new TicketComposerUploadInput
            {
                TicketId = fixture.Ticket.Id,
                FileName = "pixel.png",
                MimeType = "image/png",
                Content = [1]
            }));

        error.Code.ShouldBe(HelpDeskErrorCodes.ProjectAccessDenied);
        await fixture.Files.DidNotReceive().UploadAsync(Arg.Any<FileUploadRequest>());
        await fixture.Structures.DidNotReceive().EnsureTicketAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Portal_owner_text_file_uses_the_normalized_mime_type()
    {
        var fixture = new UploadFixture(isRequester: true);

        await fixture.Service.UploadPendingAsync(new TicketComposerUploadInput
        {
            TicketId = fixture.Ticket.Id,
            FileName = "notes.txt",
            MimeType = "application/octet-stream",
            Content = [65]
        });

        await fixture.Files.Received(1).UploadAsync(Arg.Is<FileUploadRequest>(request =>
            request.FileName == "notes.txt" &&
            request.MimeType == "text/plain"));
    }

    [Fact]
    public async Task Non_owner_without_manage_attachments_cannot_upload()
    {
        var fixture = new UploadFixture(isRequester: false);

        var error = await Should.ThrowAsync<AbpAuthorizationException>(() =>
            fixture.Service.UploadPendingAsync(new TicketComposerUploadInput
            {
                TicketId = fixture.Ticket.Id,
                FileName = "pixel.png",
                MimeType = "image/png",
                Content = [1]
            }));

        error.ShouldNotBeNull();
        await fixture.Files.DidNotReceive().UploadAsync(Arg.Any<FileUploadRequest>());
        await fixture.Structures.DidNotReceive().EnsureTicketAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rejected_type_is_not_uploaded()
    {
        var fixture = new UploadFixture(isRequester: true);

        var error = await Should.ThrowAsync<BusinessException>(() =>
            fixture.Service.UploadPendingAsync(new TicketComposerUploadInput
            {
                TicketId = fixture.Ticket.Id,
                FileName = "payload.exe",
                MimeType = "application/octet-stream",
                Content = [1]
            }));

        error.Code.ShouldBe(TicketingErrorCodes.AttachmentTypeNotAllowed);
        await fixture.Files.DidNotReceive().UploadAsync(Arg.Any<FileUploadRequest>());
    }

    [Fact]
    public async Task Empty_attachment_is_rejected()
    {
        var fixture = new UploadFixture(isRequester: true);

        var error = await Should.ThrowAsync<BusinessException>(() =>
            fixture.Service.UploadPendingAsync(new TicketComposerUploadInput
            {
                TicketId = fixture.Ticket.Id,
                FileName = "notes.txt",
                MimeType = "text/plain",
                Content = []
            }));

        error.Code.ShouldBe(TicketingErrorCodes.InvalidCommentAttachmentFileSize);
        await fixture.Files.DidNotReceive().UploadAsync(Arg.Any<FileUploadRequest>());
    }

    [Fact]
    public async Task Oversized_attachment_is_rejected_before_upload()
    {
        var fixture = new UploadFixture(isRequester: true, maxBytes: 4);

        var error = await Should.ThrowAsync<BusinessException>(() =>
            fixture.Service.UploadPendingAsync(new TicketComposerUploadInput
            {
                TicketId = fixture.Ticket.Id,
                FileName = "notes.txt",
                MimeType = "text/plain",
                Content = [1, 2, 3, 4, 5]
            }));

        error.Code.ShouldBe(TicketingErrorCodes.InvalidCommentAttachmentFileSize);
        await fixture.Files.DidNotReceive().UploadAsync(Arg.Any<FileUploadRequest>());
    }

    [Fact]
    public async Task Get_refuses_a_file_that_is_not_a_ticket_attachment()
    {
        var fixture = new UploadFixture(isRequester: true);
        var fileId = Guid.NewGuid();
        fixture.Files.GetAsync(fileId).Returns(new FileReferenceDto
        {
            Id = fileId,
            FileName = "payroll.pdf",
            StructureKey = "OtherStructure",
            EntityType = "Other.Entity",
            EntityId = Guid.NewGuid()
        });

        var error = await Should.ThrowAsync<BusinessException>(() => fixture.Service.GetAsync(fileId));
        error.Code.ShouldBe(TicketingErrorCodes.CommentAttachmentNotFound);
    }

    private sealed class UploadFixture
    {
        public Ticket Ticket { get; }
        public IFileStorageIntegrationService Files { get; } = Substitute.For<IFileStorageIntegrationService>();
        public HelpDeskAttachmentStructureEnsurer Structures { get; }
        public TicketFileAppService Service { get; }

        public UploadFixture(bool isRequester, bool restrictProjects = false, long? maxBytes = null)
        {
            var requesterId = Guid.NewGuid();
            Ticket = new Ticket(
                Guid.NewGuid(),
                "T-29",
                "QA B31 1111",
                "Portal attachment",
                TicketPriority.Normal,
                requesterId,
                requesterContact: "portal.user@offline.test",
                tenantId: Guid.NewGuid(),
                workflow: DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid),
                projectId: Guid.NewGuid());

            var tickets = Substitute.For<ITicketRepository>();
            tickets.FindAsync(Ticket.Id, true, Arg.Any<CancellationToken>()).Returns(Ticket);
            Files.UploadAsync(Arg.Any<FileUploadRequest>()).Returns(call =>
            {
                var request = call.Arg<FileUploadRequest>();
                return new FileReferenceDto
                {
                    Id = Guid.NewGuid(),
                    FileName = request.FileName,
                    MimeType = request.MimeType,
                    SizeInBytes = request.Content.LongLength
                };
            });

            var repository = Substitute.For<IFileStructureRepository>();
            Structures = Substitute.For<HelpDeskAttachmentStructureEnsurer>(
                repository,
                Substitute.For<IGuidGenerator>(),
                Microsoft.Extensions.Options.Options.Create(new FileManagerOptions()),
                NullLogger<HelpDeskAttachmentStructureEnsurer>.Instance);
            Structures.EnsureAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

            var service = new PortalTicketFileAppService(tickets, Files, Structures);
            if (maxBytes.HasValue)
            {
                service.MaxBytes = maxBytes.Value;
            }

            Service = service;
            var user = Substitute.For<ICurrentUser>();
            user.Id.Returns(isRequester ? requesterId : Guid.NewGuid());
            var services = new ServiceCollection();
            services.AddSingleton(user);
            if (restrictProjects)
            {
                var checker = Substitute.For<IHelpDeskProjectAccessChecker>();
                checker.GetScopeAsync(Arg.Any<CancellationToken>())
                    .Returns(HelpDeskProjectAccessScope.Restricted(Array.Empty<Guid>()));
                services.AddSingleton(checker);
            }

            Service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        }
    }

    private sealed class PortalTicketFileAppService : TicketFileAppService
    {
        public PortalTicketFileAppService(
            ITicketRepository ticketRepository,
            IFileStorageIntegrationService fileStorageIntegrationService,
            HelpDeskAttachmentStructureEnsurer attachmentStructure)
            : base(ticketRepository, fileStorageIntegrationService, attachmentStructure)
        {
        }

        protected override Task<bool> HasPermissionAsync(string permission)
        {
            if (permission == TicketingPermissions.Comments.ManageAttachments)
            {
                return Task.FromResult(false);
            }

            if (permission == TicketingPermissions.Tickets.My)
            {
                return Task.FromResult(true);
            }

            return Task.FromResult(false);
        }

        public long? MaxBytes { get; set; }

        protected override long GetMaxAttachmentBytes()
            => MaxBytes ?? base.GetMaxAttachmentBytes();
    }
}

public class TicketCreateAttachmentStoreTests
{
    [Fact]
    public async Task Two_files_are_uploaded_once_each_and_both_results_are_returned()
    {
        var ticketId = Guid.NewGuid();
        var files = Substitute.For<IFileStorageIntegrationService>();
        var calls = 0;
        files.UploadAsync(Arg.Any<FileUploadRequest>()).Returns(call =>
        {
            var request = call.Arg<FileUploadRequest>();
            calls++;
            return new FileReferenceDto
            {
                Id = calls == 1
                    ? Guid.Parse("11111111-1111-1111-1111-111111111111")
                    : Guid.Parse("22222222-2222-2222-2222-222222222222"),
                FileName = Path.GetFileNameWithoutExtension(request.FileName) + ".webp",
                MimeType = "image/webp",
                SizeInBytes = request.Content.Length,
                StructureKey = request.StructureKey,
                EntityId = request.EntityId
            };
        });
        var structure = Substitute.For<HelpDeskAttachmentStructureEnsurer>(
            Substitute.For<IFileStructureRepository>(),
            Substitute.For<IGuidGenerator>(),
            Microsoft.Extensions.Options.Options.Create(new FileManagerOptions()),
            NullLogger<HelpDeskAttachmentStructureEnsurer>.Instance);
        var items = Substitute.For<IFileItemRepository>();
        var store = new TicketCreateAttachmentStore(
            files,
            structure,
            items,
            Microsoft.Extensions.Options.Options.Create(new FileManagerOptions()));

        var saved = await store.SaveAsync(ticketId,
        [
            new CreateMyTicketAttachmentInput { FileName = "one.png", MimeType = "image/png", Content = [1, 2] },
            new CreateMyTicketAttachmentInput { FileName = "two.png", MimeType = "image/png", Content = [3, 4, 5] }
        ]);

        saved.Select(file => file.FileName).ShouldBe(new[] { "one.webp", "two.webp" });
        saved.Select(file => file.Id).ShouldBe(new[]
        {
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Guid.Parse("22222222-2222-2222-2222-222222222222")
        });
        await items.ReceivedWithAnyArgs(1).FindAsync(Guid.Empty);
        await structure.Received(1).EnsureTicketAsync(Arg.Any<CancellationToken>());
        await files.Received(2).UploadAsync(Arg.Is<FileUploadRequest>(request =>
            request.EntityId == ticketId &&
            request.StructureKey == TicketingConsts.TicketCommentAttachmentStructureKey));
    }

    [Fact]
    public async Task The_second_blob_failure_is_not_swallowed()
    {
        var files = Substitute.For<IFileStorageIntegrationService>();
        var calls = 0;
        files.UploadAsync(Arg.Any<FileUploadRequest>()).Returns(_ =>
        {
            calls++;
            if (calls == 2)
            {
                throw new InvalidOperationException("blob container");
            }

            return new FileReferenceDto
            {
                Id = Guid.NewGuid(),
                FileName = "one.webp",
                MimeType = "image/webp",
                SizeInBytes = 1
            };
        });
        var store = new TicketCreateAttachmentStore(
            files,
            Substitute.For<HelpDeskAttachmentStructureEnsurer>(
                Substitute.For<IFileStructureRepository>(),
                Substitute.For<IGuidGenerator>(),
                Microsoft.Extensions.Options.Options.Create(new FileManagerOptions()),
                NullLogger<HelpDeskAttachmentStructureEnsurer>.Instance),
            Substitute.For<IFileItemRepository>(),
            Microsoft.Extensions.Options.Options.Create(new FileManagerOptions()));

        var error = await Should.ThrowAsync<InvalidOperationException>(() => store.SaveAsync(
            Guid.NewGuid(),
            [
                new CreateMyTicketAttachmentInput { FileName = "one.png", MimeType = "image/png", Content = [1] },
                new CreateMyTicketAttachmentInput { FileName = "two.png", MimeType = "image/png", Content = [2] }
            ]));

        error.Message.ShouldBe("blob container");
        calls.ShouldBe(2);
    }
}
