using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileMigration;
using SufiChain.SufiPlatform.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Data;

/// <summary>
/// Copies ticket comment files off the public HelpDeskAttachments structure onto the private ticket structure.
/// A second run finds nothing to move because those rows no longer use the public key.
/// </summary>
public class TicketAttachmentPrivateStructureMigrator : ITransientDependency
{
    private readonly IFileItemRepository _fileItemRepository;
    private readonly IFileFolderRepository _fileFolderRepository;
    private readonly FileBlobMigrationService _blobMigrationService;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<TicketAttachmentPrivateStructureMigrator> _logger;

    public TicketAttachmentPrivateStructureMigrator(
        IFileItemRepository fileItemRepository,
        IFileFolderRepository fileFolderRepository,
        FileBlobMigrationService blobMigrationService,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        ILogger<TicketAttachmentPrivateStructureMigrator> logger)
    {
        _fileItemRepository = fileItemRepository;
        _fileFolderRepository = fileFolderRepository;
        _blobMigrationService = blobMigrationService;
        _guidGenerator = guidGenerator;
        _currentTenant = currentTenant;
        _logger = logger;
    }

    public virtual async Task MoveAsync(CancellationToken cancellationToken = default)
    {
        var folder = await EnsureTicketFolderAsync();
        var files = await _fileItemRepository.GetByStructureKeyAsync(
            HelpDeskConsts.AttachmentStructureKey,
            cancellationToken);

        foreach (var file in files)
        {
            if (!string.Equals(file.EntityType, HelpDeskConsts.TicketCommentAttachmentEntityType, StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                await _blobMigrationService.MigrateFileAsync(
                    file,
                    HelpDeskConsts.TicketAttachmentStructureKey,
                    folder.Id,
                    deleteSourceAfterVerify: true,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(
                    ex,
                    "Ticket attachment '{FileId}' stayed on '{StructureKey}' because blob migration failed.",
                    file.Id,
                    HelpDeskConsts.AttachmentStructureKey);
            }
        }
    }

    private async Task<FileFolder> EnsureTicketFolderAsync()
    {
        var rootPath = "/" + HelpDeskConsts.TicketAttachmentStructureKey;
        var root = await _fileFolderRepository.FindByPathAsync(rootPath, _currentTenant.Id);
        if (root == null)
        {
            root = new FileFolder(
                _guidGenerator.Create(),
                _currentTenant.Id,
                BusinessLocalizationKeys.FileStructureDisplayName(HelpDeskConsts.TicketAttachmentStructureKey),
                rootPath,
                FolderType.Structure,
                structureKey: HelpDeskConsts.TicketAttachmentStructureKey);
            root.SetDisplayProperties(
                "folder",
                null,
                BusinessLocalizationKeys.FileStructureDescription(HelpDeskConsts.TicketAttachmentStructureKey));
            await _fileFolderRepository.InsertAsync(root, autoSave: true);
        }

        var folder = await _fileFolderRepository.FindByPathAsync(HelpDeskConsts.TicketAttachmentFolderPath, _currentTenant.Id);
        if (folder != null)
        {
            return folder;
        }

        folder = new FileFolder(
            _guidGenerator.Create(),
            _currentTenant.Id,
            HelpDeskConsts.TicketAttachmentFolderNameKey,
            HelpDeskConsts.TicketAttachmentFolderPath,
            FolderType.Custom,
            root.Id,
            HelpDeskConsts.TicketAttachmentStructureKey);
        folder.SetDisplayProperties("folder", null, HelpDeskConsts.TicketAttachmentFolderDescriptionKey);
        await _fileFolderRepository.InsertAsync(folder, autoSave: true);
        return folder;
    }
}
