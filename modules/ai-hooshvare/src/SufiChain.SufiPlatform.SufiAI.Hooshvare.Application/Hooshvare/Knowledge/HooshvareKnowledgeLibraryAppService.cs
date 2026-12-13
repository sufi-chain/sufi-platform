using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;

[Authorize(AIHooshvarePermissions.Default)]
public class HooshvareKnowledgeLibraryAppService : SufiApplicationService, IHooshvareKnowledgeLibraryAppService
{
    protected IHooshvareDefinitionRepository DefinitionRepository { get; }
    protected HooshvareKnowledgeFolderService FolderService { get; }
    protected HooshvareKnowledgeIndexer Indexer { get; }
    protected IFileStorageTrustedService FileStorage { get; }
    protected IBackgroundJobManager BackgroundJobManager { get; }
    protected ISufiAIRagService RagService { get; }
    protected HooshvareKnowledgeOptions Options { get; }

    public HooshvareKnowledgeLibraryAppService(
        IHooshvareDefinitionRepository definitionRepository,
        HooshvareKnowledgeFolderService folderService,
        HooshvareKnowledgeIndexer indexer,
        IFileStorageTrustedService fileStorage,
        IBackgroundJobManager backgroundJobManager,
        ISufiAIRagService ragService,
        IOptions<HooshvareKnowledgeOptions> options)
    {
        DefinitionRepository = definitionRepository;
        FolderService = folderService;
        Indexer = indexer;
        FileStorage = fileStorage;
        BackgroundJobManager = backgroundJobManager;
        RagService = ragService;
        Options = options.Value;
    }

    [Authorize(AIHooshvarePermissions.Edit)]
    public virtual async Task<HooshvareKnowledgeLibraryDto> GetAsync(Guid hooshvareId)
    {
        var definition = await GetDefinitionAsync(hooshvareId);
        var folderPath = await FolderService.EnsureFolderAsync(definition);
        return await BuildLibraryAsync(definition, folderPath);
    }

    [Authorize(AIHooshvarePermissions.Edit)]
    public virtual async Task<HooshvareKnowledgeLibraryDto> RegisterUploadsAsync(
        Guid hooshvareId,
        RegisterHooshvareKnowledgeUploadsInput input)
    {
        Check.NotNull(input, nameof(input));
        var definition = await GetDefinitionAsync(hooshvareId);

        foreach (var fileId in input.FileIds.Where(id => id != Guid.Empty).Distinct())
        {
            var file = await GetLibraryFileAsync(hooshvareId, fileId);
            if (!HooshvareKnowledgeLibraryConsts.IsSupported(file.FileName))
            {
                await FileStorage.DeleteAsync(file.Id);
                throw new BusinessException(
                        HooshvareKnowledgeLibraryConsts.GetExtension(file.FileName) == ".doc"
                            ? AIHooshvareErrorCodes.KnowledgeLegacyWordNotSupported
                            : AIHooshvareErrorCodes.KnowledgeFileTypeNotSupported)
                    .WithData("Extension", HooshvareKnowledgeLibraryConsts.GetExtension(file.FileName))
                    .WithData("FileName", file.FileName);
            }

            if (HooshvareKnowledgeIndexer.IsTooLarge(file.SizeInBytes, Options))
            {
                await FileStorage.DeleteAsync(file.Id);
                throw new BusinessException(AIHooshvareErrorCodes.KnowledgeFileTooLarge)
                    .WithData("FileName", file.FileName);
            }

            await QueueAsync(hooshvareId, file.Id);
        }

        return await BuildLibraryAsync(definition, HooshvareKnowledgeFolderService.GetFolderPath(definition));
    }

    [Authorize(AIHooshvarePermissions.Edit)]
    public virtual async Task DeleteFileAsync(Guid hooshvareId, Guid fileId)
    {
        var definition = await GetDefinitionAsync(hooshvareId);
        var file = await GetLibraryFileAsync(hooshvareId, fileId);
        await Indexer.RemoveAsync(definition, file);
    }

    [Authorize(AIHooshvarePermissions.Edit)]
    public virtual async Task<int> ReindexAsync(Guid hooshvareId, bool forceReconvert = false)
    {
        var definition = await GetDefinitionAsync(hooshvareId);
        await FolderService.EnsureFolderAsync(definition);

        var originals = await GetOriginalsAsync(hooshvareId);
        foreach (var file in originals.Where(file => HooshvareKnowledgeLibraryConsts.IsSupported(file.FileName)))
        {
            await QueueAsync(hooshvareId, file.Id, forceReconvert);
        }

        return originals.Count;
    }

    protected virtual async Task QueueAsync(Guid hooshvareId, Guid fileId, bool forceReconvert = false)
    {
        await Indexer.MarkPendingAsync(fileId);
        await BackgroundJobManager.EnqueueAsync(new HooshvareKnowledgeIndexJobArgs
        {
            TenantId = CurrentTenant.Id,
            HooshvareId = hooshvareId,
            FileId = fileId,
            ForceReconvert = forceReconvert
        });
    }

    protected virtual async Task<HooshvareKnowledgeLibraryDto> BuildLibraryAsync(HooshvareDefinition definition, string folderPath)
    {
        var originals = await GetOriginalsAsync(definition.Id);
        return new HooshvareKnowledgeLibraryDto
        {
            HooshvareId = definition.Id,
            FolderPath = folderPath,
            IsRagAvailable = await RagService.IsAvailableAsync(),
            MaxFileSizeBytes = Options.MaxFileSizeBytes,
            MaxVisionPagesPerPdf = Options.MaxVisionPagesPerPdf,
            MaxVisionImagesPerDocument = Options.MaxVisionImagesPerDocument,
            Files = originals
                .OrderByDescending(file => file.CreationTime)
                .Select(MapFile)
                .ToList()
        };
    }

    protected virtual async Task<List<FileReferenceDto>> GetOriginalsAsync(Guid hooshvareId)
    {
        var files = await FileStorage.GetListByEntityAsync(
            HooshvareKnowledgeLibraryConsts.EntityType,
            hooshvareId,
            HooshvareKnowledgeLibraryConsts.StructureKey);
        return files.Where(file => HooshvareKnowledgeIndexer.IsLibraryOriginal(file, hooshvareId)).ToList();
    }

    protected virtual async Task<FileReferenceDto> GetLibraryFileAsync(Guid hooshvareId, Guid fileId)
    {
        var file = await FileStorage.FindAsync(fileId);
        if (file == null || !HooshvareKnowledgeIndexer.IsLibraryOriginal(file, hooshvareId))
        {
            throw new BusinessException(AIHooshvareErrorCodes.KnowledgeFileNotInLibrary)
                .WithData("FileId", fileId);
        }

        return file;
    }

    protected virtual async Task<HooshvareDefinition> GetDefinitionAsync(Guid hooshvareId)
    {
        return await DefinitionRepository.FindAsync(hooshvareId)
            ?? throw new EntityNotFoundException(typeof(HooshvareDefinition), hooshvareId);
    }

    protected virtual HooshvareKnowledgeFileDto MapFile(FileReferenceDto file)
    {
        return new HooshvareKnowledgeFileDto
        {
            FileId = file.Id,
            FileName = file.FileName,
            MimeType = file.MimeType,
            SizeInBytes = file.SizeInBytes,
            CreationTime = file.CreationTime,
            Status = file.Properties.TryGetValue(HooshvareKnowledgeLibraryConsts.StatusProperty, out var status)
                && Enum.TryParse<HooshvareKnowledgeFileStatus>(status, ignoreCase: true, out var parsed)
                    ? parsed
                    : HooshvareKnowledgeFileStatus.Pending,
            ErrorCode = file.Properties.GetValueOrDefault(HooshvareKnowledgeLibraryConsts.ErrorProperty),
            ErrorData = file.Properties.GetValueOrDefault(HooshvareKnowledgeLibraryConsts.ErrorDataProperty),
            DerivedFileId = HooshvareKnowledgeIndexer.GetGuidProperty(file, HooshvareKnowledgeLibraryConsts.DerivedFileIdProperty),
            ChunkCount = file.Properties.TryGetValue(HooshvareKnowledgeLibraryConsts.ChunkCountProperty, out var chunks)
                && int.TryParse(chunks, NumberStyles.Integer, CultureInfo.InvariantCulture, out var chunkCount)
                    ? chunkCount
                    : 0,
            IndexedAt = file.Properties.TryGetValue(HooshvareKnowledgeLibraryConsts.IndexedAtProperty, out var indexedAt)
                && DateTime.TryParse(indexedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var indexedAtValue)
                    ? indexedAtValue
                    : null,
            ConversionTokens = ParseLong(file, HooshvareKnowledgeLibraryConsts.ConversionTokensProperty),
            ConversionCalls = (int)(ParseLong(file, HooshvareKnowledgeLibraryConsts.ConversionCallsProperty) ?? 0),
            SkippedParts = (int)(ParseLong(file, HooshvareKnowledgeLibraryConsts.SkippedPartsProperty) ?? 0)
        };
    }

    private static long? ParseLong(FileReferenceDto file, string name) =>
        file.Properties.TryGetValue(name, out var raw)
        && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
}
