using System.Linq;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileMigration;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.Localization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Data;

public class HelpDeskAttachmentFolderDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IFileFolderRepository _fileFolderRepository;
    private readonly IFileItemRepository _fileItemRepository;
    private readonly IFileStructureRepository _fileStructureRepository;
    private readonly FileBlobMigrationService _blobMigrationService;
    private readonly ILocalizationTextSeeder _localizationTextSeeder;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ICurrentTenant _currentTenant;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly HelpDeskAttachmentStructureEnsurer _structureEnsurer;
    private readonly TicketAttachmentPrivateStructureMigrator _ticketMigrator;
    private readonly ILogger<HelpDeskAttachmentFolderDataSeedContributor> _logger;

    public HelpDeskAttachmentFolderDataSeedContributor(
        IFileFolderRepository fileFolderRepository,
        IFileItemRepository fileItemRepository,
        IFileStructureRepository fileStructureRepository,
        FileBlobMigrationService blobMigrationService,
        ILocalizationTextSeeder localizationTextSeeder,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IAsyncQueryableExecuter asyncExecuter,
        HelpDeskAttachmentStructureEnsurer structureEnsurer,
        TicketAttachmentPrivateStructureMigrator ticketMigrator,
        ILogger<HelpDeskAttachmentFolderDataSeedContributor> logger)
    {
        _fileFolderRepository = fileFolderRepository;
        _fileItemRepository = fileItemRepository;
        _fileStructureRepository = fileStructureRepository;
        _blobMigrationService = blobMigrationService;
        _localizationTextSeeder = localizationTextSeeder;
        _guidGenerator = guidGenerator;
        _currentTenant = currentTenant;
        _asyncExecuter = asyncExecuter;
        _structureEnsurer = structureEnsurer;
        _ticketMigrator = ticketMigrator;
        _logger = logger;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (_currentTenant.Change(context?.TenantId))
        {
            await _structureEnsurer.EnsureAsync();
            await _structureEnsurer.EnsureTicketAsync();
            await SeedTextsAsync(context?.TenantId);

            var root = await EnsureStructureRootAsync();
            await EnsureDedicatedFolderAsync(
                root,
                HelpDeskConsts.TicketCommentAttachmentFolderSegment,
                HelpDeskConsts.TicketCommentAttachmentFolderNameKey,
                HelpDeskConsts.TicketCommentAttachmentFolderDescriptionKey,
                HelpDeskConsts.LegacyTicketCommentAttachmentStructureKey);
            await EnsureDedicatedFolderAsync(
                root,
                HelpDeskConsts.ArticleAttachmentFolderSegment,
                HelpDeskConsts.ArticleAttachmentFolderNameKey,
                HelpDeskConsts.ArticleAttachmentFolderDescriptionKey,
                HelpDeskConsts.LegacyArticleAttachmentStructureKey);
            await _ticketMigrator.MoveAsync();
        }
    }

    private async Task SeedTextsAsync(Guid? tenantId)
    {
        await _localizationTextSeeder.UpsertStructureTextsAsync(
            HelpDeskFileStructureSeedTexts.ResourceName,
            HelpDeskFileStructureSeedTexts.StructureKey,
            HelpDeskFileStructureSeedTexts.DisplayName,
            HelpDeskFileStructureSeedTexts.Description,
            tenantId);
        await _localizationTextSeeder.UpsertStructureTextsAsync(
            HelpDeskFileStructureSeedTexts.ResourceName,
            HelpDeskConsts.TicketAttachmentStructureKey,
            HelpDeskFileStructureSeedTexts.TicketStructureDisplayName,
            HelpDeskFileStructureSeedTexts.TicketStructureDescription,
            tenantId);
        await _localizationTextSeeder.UpsertAsync(
            HelpDeskFileStructureSeedTexts.ResourceName,
            HelpDeskConsts.TicketAttachmentFolderNameKey,
            HelpDeskFileStructureSeedTexts.TicketCommentFolderName,
            tenantId);
        await _localizationTextSeeder.UpsertAsync(
            HelpDeskFileStructureSeedTexts.ResourceName,
            HelpDeskConsts.TicketAttachmentFolderDescriptionKey,
            HelpDeskFileStructureSeedTexts.TicketCommentFolderDescription,
            tenantId);

        await _localizationTextSeeder.UpsertAsync(
            HelpDeskFileStructureSeedTexts.ResourceName,
            HelpDeskConsts.TicketCommentAttachmentFolderNameKey,
            HelpDeskFileStructureSeedTexts.TicketCommentFolderName,
            tenantId);
        await _localizationTextSeeder.UpsertAsync(
            HelpDeskFileStructureSeedTexts.ResourceName,
            HelpDeskConsts.TicketCommentAttachmentFolderDescriptionKey,
            HelpDeskFileStructureSeedTexts.TicketCommentFolderDescription,
            tenantId);
        await _localizationTextSeeder.UpsertAsync(
            HelpDeskFileStructureSeedTexts.ResourceName,
            HelpDeskConsts.ArticleAttachmentFolderNameKey,
            HelpDeskFileStructureSeedTexts.ArticleFolderName,
            tenantId);
        await _localizationTextSeeder.UpsertAsync(
            HelpDeskFileStructureSeedTexts.ResourceName,
            HelpDeskConsts.ArticleAttachmentFolderDescriptionKey,
            HelpDeskFileStructureSeedTexts.ArticleFolderDescription,
            tenantId);
    }

    private async Task<FileFolder> EnsureStructureRootAsync()
    {
        var path = "/" + HelpDeskConsts.AttachmentStructureKey;
        var existing = await _fileFolderRepository.FindByPathAsync(path, _currentTenant.Id);
        if (existing != null)
        {
            return existing;
        }

        var folder = new FileFolder(
            _guidGenerator.Create(),
            _currentTenant.Id,
            BusinessLocalizationKeys.FileStructureDisplayName(HelpDeskConsts.AttachmentStructureKey),
            path,
            FolderType.Structure,
            structureKey: HelpDeskConsts.AttachmentStructureKey);
        folder.SetDisplayProperties(
            "folder",
            null,
            BusinessLocalizationKeys.FileStructureDescription(HelpDeskConsts.AttachmentStructureKey));
        await _fileFolderRepository.InsertAsync(folder, autoSave: true);
        return folder;
    }

    private async Task EnsureDedicatedFolderAsync(
        FileFolder root,
        string segment,
        string displayNameKey,
        string descriptionKey,
        string legacyStructureKey)
    {
        var path = root.Path.TrimEnd('/') + "/" + segment;
        var dedicated = await _fileFolderRepository.FindByPathAsync(path, _currentTenant.Id);
        var legacy = await _fileFolderRepository.FindByPathAsync("/" + segment, _currentTenant.Id);

        if (dedicated == null && legacy != null && legacy.Id != root.Id)
        {
            dedicated = await MoveLegacyFolderAsync(legacy, root, path, displayNameKey, descriptionKey);
            legacy = null;
        }

        if (dedicated == null)
        {
            dedicated = new FileFolder(
                _guidGenerator.Create(),
                _currentTenant.Id,
                displayNameKey,
                path,
                FolderType.Custom,
                root.Id,
                HelpDeskConsts.AttachmentStructureKey);
            dedicated.SetDisplayProperties("folder", null, descriptionKey);
            await _fileFolderRepository.InsertAsync(dedicated, autoSave: true);
        }
        else
        {
            dedicated.MoveTo(root.Id, dedicated.Path);
            dedicated.SetStructureKey(HelpDeskConsts.AttachmentStructureKey);
            dedicated.MarkAsCustom();
            dedicated.Rename(displayNameKey, dedicated.Path);
            dedicated.SetDisplayProperties("folder", null, descriptionKey);
            await _fileFolderRepository.UpdateAsync(dedicated, autoSave: true);
        }

        var migrationFailed = await MigrateLegacyFilesAsync(legacyStructureKey, dedicated.Id);
        if (!migrationFailed)
        {
            await DeleteLegacyStructureAsync(legacyStructureKey);
        }

        if (legacy != null && legacy.Id != dedicated.Id)
        {
            await DeleteEmptyLegacyFolderAsync(legacy);
        }
    }

    private async Task<FileFolder> MoveLegacyFolderAsync(
        FileFolder legacy,
        FileFolder root,
        string path,
        string displayNameKey,
        string descriptionKey)
    {
        var descendants = await _fileFolderRepository.GetDescendantsAsync(legacy.Id);
        var oldPath = legacy.Path;
        legacy.MoveTo(root.Id, path);
        legacy.MarkAsCustom();
        legacy.SetStructureKey(HelpDeskConsts.AttachmentStructureKey);
        legacy.Rename(displayNameKey, path);
        legacy.SetDisplayProperties("folder", null, descriptionKey);
        await _fileFolderRepository.UpdateAsync(legacy, autoSave: true);

        foreach (var descendant in descendants)
        {
            if (descendant.Id == legacy.Id ||
                !descendant.Path.StartsWith(oldPath + "/", StringComparison.Ordinal))
            {
                continue;
            }

            descendant.SetPath(path + descendant.Path[oldPath.Length..]);
            descendant.SetStructureKey(HelpDeskConsts.AttachmentStructureKey);
            await _fileFolderRepository.UpdateAsync(descendant, autoSave: true);
        }

        return legacy;
    }

    private async Task<bool> MigrateLegacyFilesAsync(string legacyStructureKey, Guid folderId)
    {
        var files = await _fileItemRepository.GetByStructureKeyAsync(legacyStructureKey);
        var failed = false;
        foreach (var file in files)
        {
            try
            {
                await _blobMigrationService.MigrateFileAsync(
                    file,
                    HelpDeskConsts.AttachmentStructureKey,
                    folderId,
                    deleteSourceAfterVerify: true);
            }
            catch (Exception ex)
            {
                failed = true;
                _logger.LogWarning(
                    ex,
                    "Help desk attachment '{FileId}' stayed on structure '{StructureKey}' because blob migration failed.",
                    file.Id,
                    legacyStructureKey);
            }
        }

        return failed;
    }

    private async Task DeleteLegacyStructureAsync(string legacyStructureKey)
    {
        var remaining = await _fileItemRepository.GetByStructureKeyAsync(legacyStructureKey);
        if (remaining.Count > 0)
        {
            return;
        }

        var structure = await _fileStructureRepository.FindByKeyAsync(legacyStructureKey);
        if (structure == null)
        {
            return;
        }

        await _fileStructureRepository.DeleteAsync(structure, autoSave: true);
        _logger.LogInformation(
            "Removed legacy help desk file structure '{StructureKey}' after moving its files into {AttachmentStructureKey}.",
            legacyStructureKey,
            HelpDeskConsts.AttachmentStructureKey);
    }

    private async Task DeleteEmptyLegacyFolderAsync(FileFolder legacy)
    {
        if (await _fileFolderRepository.HasChildrenAsync(legacy.Id))
        {
            return;
        }

        var query = await _fileItemRepository.GetQueryableAsync();
        var hasFiles = await _asyncExecuter.AnyAsync(query.Where(x => x.FolderId == legacy.Id));
        if (hasFiles)
        {
            return;
        }

        await _fileFolderRepository.DeleteAsync(legacy, autoSave: true);
    }
}
