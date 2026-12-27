using System.IO;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.BlobStoring.S3Provider;
using SufiChain.SufiPlatform.FileManager.AccessControl;
using SufiChain.SufiPlatform.FileManager.Caching;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileMigration;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiPlatform.FileManager.Storage;
using SufiChain.SufiPlatform.SufiWorks.Data;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using Volo.Abp.BlobStoring;
using Volo.Abp.Data;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;

public class TicketAttachmentPrivacyTests
{
    [Fact]
    public async Task TicketAttachment_Anonymous_Download_Forbidden()
    {
        var options = new FileManagerOptions();
        options.DefineStructure(HelpDeskConsts.AttachmentStructureKey).IsPublic(true);
        HelpDeskAttachmentStructureDefinition.Apply(options);
        var ticket = options.Structures.Single(structure => structure.Key == HelpDeskConsts.TicketAttachmentStructureKey);
        ticket.IsPublicAccess.ShouldBeFalse();

        var fixture = new DownloadFixture();
        var fileId = Guid.NewGuid();
        fixture.AddFile(fileId, HelpDeskConsts.TicketAttachmentStructureKey, isPublic: ticket.IsPublicAccess);

        var result = await fixture.Service.GetDownloadContentAsync(fileId, token: null);

        result.IsForbidden.ShouldBeTrue();
        result.Content.ShouldBeNull();
    }

    [Fact]
    public async Task KbArticleAttachment_PublicKb_Anonymous_Downloads()
    {
        var options = new FileManagerOptions();
        HelpDeskAttachmentStructureDefinition.Apply(options);
        var article = options.Structures.Single(structure => structure.Key == KnowledgeBaseConsts.ArticleAttachmentStructureKey);
        article.IsPublicAccess.ShouldBeTrue();
        article.Key.ShouldBe(HelpDeskConsts.AttachmentStructureKey);

        var fixture = new DownloadFixture();
        var fileId = Guid.NewGuid();
        fixture.AddFile(fileId, HelpDeskConsts.AttachmentStructureKey, isPublic: true);

        var result = await fixture.Service.GetDownloadContentAsync(fileId, token: null);

        result.IsForbidden.ShouldBeFalse();
        result.Content.ShouldNotBeNull();
        result.Content!.FileName.ShouldBe("article.pdf");
    }

    [Fact]
    public async Task Migration_MovesExistingTicketAttachments_Idempotent()
    {
        var ticketFile = new FileItem(
            Guid.NewGuid(),
            null,
            "stored.bin",
            "secret.pdf",
            "blob-ticket",
            "application/pdf",
            4,
            FileType.Document,
            HelpDeskConsts.AttachmentStructureKey);
        ticketFile.AssociateWith(HelpDeskConsts.TicketCommentAttachmentEntityType, Guid.NewGuid());

        var articleFile = new FileItem(
            Guid.NewGuid(),
            null,
            "stored.bin",
            "article.pdf",
            "blob-article",
            "application/pdf",
            4,
            FileType.Document,
            HelpDeskConsts.AttachmentStructureKey);
        articleFile.AssociateWith(KnowledgeBaseConsts.ArticleAttachmentEntityType, Guid.NewGuid());

        var files = new List<FileItem> { ticketFile, articleFile };
        var items = Substitute.For<IFileItemRepository>();
        items.GetByStructureKeyAsync(HelpDeskConsts.AttachmentStructureKey, Arg.Any<CancellationToken>())
            .Returns(_ => files.Where(file => file.StructureKey == HelpDeskConsts.AttachmentStructureKey).ToList());

        var storedFolders = new Dictionary<string, FileFolder>(StringComparer.Ordinal);
        var folders = Substitute.For<IFileFolderRepository>();
        folders.FindByPathAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                storedFolders.TryGetValue(call.ArgAt<string>(0), out var found);
                return found;
            });
        folders.InsertAsync(Arg.Any<FileFolder>(), true, Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var folder = call.Arg<FileFolder>();
                storedFolders[folder.Path] = folder;
                return folder;
            });

        var source = Substitute.For<IBlobContainer>();
        var destination = Substitute.For<IBlobContainer>();
        source.GetOrNullAsync(ticketFile.BlobName, Arg.Any<CancellationToken>())
            .Returns(_ => new MemoryStream(new byte[] { 1, 2, 3, 4 }));
        destination.ExistsAsync(ticketFile.BlobName, Arg.Any<CancellationToken>()).Returns(false, true);
        var containers = Substitute.For<IStructureBlobContainerProvider>();
        containers.GetWriteContainerAsync(HelpDeskConsts.TicketAttachmentStructureKey, Arg.Any<CancellationToken>())
            .Returns(new StructureBlobContainerResult(destination, FileStructureStorageProvider.FileSystem));
        containers.GetContainerAsync(
                HelpDeskConsts.AttachmentStructureKey,
                Arg.Any<FileStructureStorageProvider?>(),
                Arg.Any<CancellationToken>())
            .Returns(source);

        var blobs = new FileBlobMigrationService(containers, items);
        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(_ => Guid.NewGuid());
        var tenant = Substitute.For<ICurrentTenant>();
        var migrator = new TicketAttachmentPrivateStructureMigrator(
            items,
            folders,
            blobs,
            guids,
            tenant,
            NullLogger<TicketAttachmentPrivateStructureMigrator>.Instance);

        await migrator.MoveAsync();
        await migrator.MoveAsync();

        ticketFile.StructureKey.ShouldBe(HelpDeskConsts.TicketAttachmentStructureKey);
        ticketFile.FolderId.ShouldBe(storedFolders[HelpDeskConsts.TicketAttachmentFolderPath].Id);
        articleFile.StructureKey.ShouldBe(HelpDeskConsts.AttachmentStructureKey);
        await items.Received(1).UpdateAsync(ticketFile, true, Arg.Any<CancellationToken>());
        await items.DidNotReceive().UpdateAsync(articleFile, Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await destination.Received(1).SaveAsync(
            ticketFile.BlobName,
            Arg.Any<Stream>(),
            true,
            Arg.Any<CancellationToken>());
    }

    private sealed class DownloadFixture
    {
        public DownloadFixture()
        {
            var repository = Substitute.For<IFileItemRepository>();
            var structures = Substitute.For<IStructureCache>();
            var containers = Substitute.For<IStructureBlobContainerProvider>();
            var blob = Substitute.For<IBlobContainer>();
            blob.GetOrNullAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(_ => new MemoryStream(new byte[] { 9, 9, 9 }));
            containers.GetContainerAsync(
                    Arg.Any<string?>(),
                    Arg.Any<FileStructureStorageProvider?>(),
                    Arg.Any<CancellationToken>())
                .Returns(blob);
            var dataFilter = Substitute.For<IDataFilter>();
            dataFilter.Disable<IMultiTenant>().Returns(Substitute.For<IDisposable>());
            var user = Substitute.For<ICurrentUser>();
            user.IsAuthenticated.Returns(false);
            Repository = repository;
            Structures = structures;
            Service = new FileItemBlobAccessService(
                repository,
                structures,
                containers,
                Substitute.For<IFileAccessTokenService>(),
                Substitute.For<IS3PublicBlobUrlProvider>(),
                Substitute.For<IS3PresignedUrlProvider>(),
                Microsoft.Extensions.Options.Options.Create(new FileManagerOptions()),
                NullLogger<FileItemBlobAccessService>.Instance,
                Substitute.For<ICurrentTenant>(),
                user,
                dataFilter,
                Substitute.For<Volo.Abp.Authorization.Permissions.IPermissionChecker>(),
                Substitute.For<IFolderAccessResolver>(),
                Substitute.For<IUserFolderAccessContextProvider>(),
                Substitute.For<IFileFolderRepository>());
        }

        private IFileItemRepository Repository { get; }
        private IStructureCache Structures { get; }
        public FileItemBlobAccessService Service { get; }

        public void AddFile(Guid id, string structureKey, bool isPublic)
        {
            var item = new FileItem(
                id,
                null,
                "stored.bin",
                "article.pdf",
                "blob-" + id.ToString("N"),
                "application/pdf",
                3,
                FileType.Document,
                structureKey);
            Repository.FindAsync(id, Arg.Any<CancellationToken>()).Returns(item);
            Structures.IsPublicAccessAsync(structureKey, Arg.Any<CancellationToken>()).Returns(isPublic);
        }
    }
}
