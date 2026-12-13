using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;

/// <summary>
/// Converts a knowledge file to Markdown, stores the derived Markdown next to the original, and indexes it
/// into the hooshvare's own workspace under <see cref="HooshvareRagSourceNames.HooshvareKnowledgeBase"/>.
/// Status is kept on the original file's extra properties.
/// </summary>
public class HooshvareKnowledgeIndexer : ITransientDependency
{
    protected IHooshvareDefinitionRepository DefinitionRepository { get; }
    protected IFileStorageTrustedService FileStorage { get; }
    protected IHooshvareMarkdownConverter Converter { get; }
    protected IHooshvareWorkspaceResolver WorkspaceResolver { get; }
    protected ISufiAIRagService RagService { get; }
    protected IClock Clock { get; }
    protected HooshvareKnowledgeOptions Options { get; }
    protected ILogger<HooshvareKnowledgeIndexer> Logger { get; }

    public HooshvareKnowledgeIndexer(
        IHooshvareDefinitionRepository definitionRepository,
        IFileStorageTrustedService fileStorage,
        IHooshvareMarkdownConverter converter,
        IHooshvareWorkspaceResolver workspaceResolver,
        ISufiAIRagService ragService,
        IClock clock,
        IOptions<HooshvareKnowledgeOptions> options,
        ILogger<HooshvareKnowledgeIndexer> logger)
    {
        DefinitionRepository = definitionRepository;
        FileStorage = fileStorage;
        Converter = converter;
        WorkspaceResolver = workspaceResolver;
        RagService = ragService;
        Clock = clock;
        Options = options.Value;
        Logger = logger;
    }

    /// <param name="forceReconvert">
    /// Convert again even when the stored Markdown matches the content hash and converter version.
    /// </param>
    public virtual async Task ProcessAsync(
        Guid hooshvareId,
        Guid fileId,
        bool forceReconvert = false,
        CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionRepository.FindAsync(hooshvareId, cancellationToken: cancellationToken);
        var file = await FileStorage.FindAsync(fileId);
        if (definition == null || file == null || !IsLibraryOriginal(file, hooshvareId))
        {
            Logger.LogDebug(
                "Skipping hooshvare knowledge indexing for a missing or foreign file. HooshvareId={HooshvareId}, FileId={FileId}",
                hooshvareId,
                fileId);
            return;
        }

        await SetStatusAsync(fileId, HooshvareKnowledgeFileStatus.Processing);

        try
        {
            if (!await RagService.IsAvailableAsync(cancellationToken))
            {
                throw new BusinessException(AIHooshvareErrorCodes.KnowledgeRagUnavailable)
                    .WithData("FileName", file.FileName);
            }

            if (IsTooLarge(file.SizeInBytes, Options))
            {
                throw new BusinessException(AIHooshvareErrorCodes.KnowledgeFileTooLarge)
                    .WithData("FileName", file.FileName);
            }

            var workspace = await WorkspaceResolver.ResolveAsync(definition.WorkspaceId, cancellationToken);
            await StoreDerivedMarkdownAsync(file, workspace.WorkspaceName, forceReconvert, cancellationToken);

            var result = await RagService.IndexDocumentAsync(new SufiAIRagIndexDocumentRequest
            {
                WorkspaceName = workspace.WorkspaceName,
                SourceName = HooshvareRagSourceNames.HooshvareKnowledgeBase,
                DocumentId = fileId.ToString("D")
            }, cancellationToken);

            if (!result.IsIndexed)
            {
                throw new BusinessException(AIHooshvareErrorCodes.KnowledgeConversionEmpty)
                    .WithData("FileName", file.FileName);
            }

            await FileStorage.SetPropertiesAsync(fileId, new Dictionary<string, string?>
            {
                [HooshvareKnowledgeLibraryConsts.StatusProperty] = HooshvareKnowledgeFileStatus.Indexed.ToString(),
                [HooshvareKnowledgeLibraryConsts.ChunkCountProperty] = result.StoredChunkCount.ToString(CultureInfo.InvariantCulture),
                [HooshvareKnowledgeLibraryConsts.IndexedAtProperty] = Clock.Now.ToString("O", CultureInfo.InvariantCulture),
                [HooshvareKnowledgeLibraryConsts.ErrorProperty] = null,
                [HooshvareKnowledgeLibraryConsts.ErrorDataProperty] = null
            });

            Logger.LogInformation(
                "Indexed hooshvare knowledge file. HooshvareId={HooshvareId}, FileId={FileId}, WorkspaceName={WorkspaceName}, ChunkCount={ChunkCount}",
                hooshvareId,
                fileId,
                workspace.WorkspaceName,
                result.StoredChunkCount);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await SetStatusAsync(fileId, HooshvareKnowledgeFileStatus.Pending);
            throw;
        }
        catch (Exception exception)
        {
            var (code, data) = exception is BusinessException business && business.Code?.StartsWith(AIHooshvareErrorCodes.Namespace + ":", StringComparison.Ordinal) == true
                ? (business.Code, file.FileName)
                : (AIHooshvareErrorCodes.KnowledgeIndexingFailed, file.FileName);

            Logger.LogWarning(
                exception,
                "Hooshvare knowledge indexing failed. HooshvareId={HooshvareId}, FileId={FileId}, ErrorCode={ErrorCode}",
                hooshvareId,
                fileId,
                code);

            await FileStorage.SetPropertiesAsync(fileId, new Dictionary<string, string?>
            {
                [HooshvareKnowledgeLibraryConsts.StatusProperty] = HooshvareKnowledgeFileStatus.Failed.ToString(),
                [HooshvareKnowledgeLibraryConsts.ErrorProperty] = code,
                [HooshvareKnowledgeLibraryConsts.ErrorDataProperty] = data,
                [HooshvareKnowledgeLibraryConsts.ChunkCountProperty] = null
            });
        }
    }

    /// <summary>
    /// Deletes the derived Markdown and the original, then asks the RAG provider to drop the document's vectors.
    /// </summary>
    public virtual async Task RemoveAsync(HooshvareDefinition definition, FileReferenceDto file, CancellationToken cancellationToken = default)
    {
        var derivedFileId = GetGuidProperty(file, HooshvareKnowledgeLibraryConsts.DerivedFileIdProperty);
        if (derivedFileId.HasValue && await FileStorage.FindAsync(derivedFileId.Value) != null)
        {
            await FileStorage.DeleteAsync(derivedFileId.Value);
        }

        await FileStorage.DeleteAsync(file.Id);

        if (!await RagService.IsAvailableAsync(cancellationToken))
        {
            return;
        }

        try
        {
            var workspace = await WorkspaceResolver.ResolveAsync(definition.WorkspaceId, cancellationToken);
            await RagService.IndexDocumentAsync(new SufiAIRagIndexDocumentRequest
            {
                WorkspaceName = workspace.WorkspaceName,
                SourceName = HooshvareRagSourceNames.HooshvareKnowledgeBase,
                DocumentId = file.Id.ToString("D")
            }, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(
                exception,
                "Removing hooshvare knowledge vectors failed; reindex the library to clean up. HooshvareId={HooshvareId}, FileId={FileId}",
                definition.Id,
                file.Id);
        }
    }

    public virtual Task MarkPendingAsync(Guid fileId) => SetStatusAsync(fileId, HooshvareKnowledgeFileStatus.Pending);

    /// <summary>
    /// Produces the derived Markdown unless the stored one was made from the same content by the same converter
    /// version; conversion is where the vision/chat tokens are spent, so reindexing reuses it by default.
    /// </summary>
    protected virtual async Task StoreDerivedMarkdownAsync(
        FileReferenceDto file,
        string workspaceName,
        bool forceReconvert,
        CancellationToken cancellationToken)
    {
        var previousDerivedId = GetGuidProperty(file, HooshvareKnowledgeLibraryConsts.DerivedFileIdProperty);
        if (HooshvareKnowledgeLibraryConsts.IsMarkdown(file.FileName))
        {
            await DeleteDerivedAsync(file.Id, previousDerivedId);
            return;
        }

        var content = await FileStorage.GetContentAsync(file.Id);
        var contentHash = ComputeContentHash(content.Content);
        if (!forceReconvert && await CanReuseDerivedAsync(file, previousDerivedId, contentHash))
        {
            Logger.LogDebug(
                "Reusing derived Markdown for an unchanged hooshvare knowledge file. FileId={FileId}, DerivedFileId={DerivedFileId}",
                file.Id,
                previousDerivedId);
            return;
        }

        var request = new HooshvareMarkdownConversionRequest
        {
            FileName = file.FileName,
            MimeType = file.MimeType,
            Content = content.Content,
            WorkspaceName = workspaceName
        };
        var markdown = await Converter.ConvertAsync(request, cancellationToken);

        Logger.LogInformation(
            "Converted hooshvare knowledge file. FileId={FileId}, ModelCalls={ModelCalls}, InputTokens={InputTokens}, OutputTokens={OutputTokens}, TotalTokens={TotalTokens}, SkippedParts={SkippedParts}",
            file.Id,
            request.Usage.ModelCalls,
            request.Usage.InputTokens,
            request.Usage.OutputTokens,
            request.Usage.TotalTokens,
            request.Usage.SkippedParts);

        if (string.IsNullOrWhiteSpace(markdown))
        {
            throw new BusinessException(AIHooshvareErrorCodes.KnowledgeConversionEmpty)
                .WithData("FileName", file.FileName);
        }

        var folderPath = await ResolveFolderPathAsync(file);
        var derived = await FileStorage.UploadAsync(new FileUploadRequest
        {
            FileName = Path.GetFileNameWithoutExtension(file.FileName) + ".md",
            Content = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(markdown),
            MimeType = "text/markdown",
            StructureKey = HooshvareKnowledgeLibraryConsts.StructureKey,
            EntityType = HooshvareKnowledgeLibraryConsts.EntityType,
            EntityId = file.EntityId,
            FolderPath = folderPath,
            AutoConfirm = true,
            Properties = new Dictionary<string, string>
            {
                [HooshvareKnowledgeLibraryConsts.DerivedFromFileIdProperty] = file.Id.ToString("D")
            }
        });

        await FileStorage.SetPropertiesAsync(file.Id, new Dictionary<string, string?>
        {
            [HooshvareKnowledgeLibraryConsts.DerivedFileIdProperty] = derived.Id.ToString("D"),
            [HooshvareKnowledgeLibraryConsts.ContentHashProperty] = contentHash,
            [HooshvareKnowledgeLibraryConsts.ConverterVersionProperty] = HooshvareKnowledgeLibraryConsts.ConverterVersion,
            [HooshvareKnowledgeLibraryConsts.ConversionTokensProperty] = request.Usage.TotalTokens.ToString(CultureInfo.InvariantCulture),
            [HooshvareKnowledgeLibraryConsts.ConversionCallsProperty] = request.Usage.ModelCalls.ToString(CultureInfo.InvariantCulture),
            [HooshvareKnowledgeLibraryConsts.SkippedPartsProperty] = request.Usage.SkippedParts.ToString(CultureInfo.InvariantCulture)
        });

        await DeleteDerivedAsync(file.Id, previousDerivedId);
    }

    protected virtual async Task<bool> CanReuseDerivedAsync(FileReferenceDto file, Guid? derivedFileId, string contentHash)
    {
        return derivedFileId.HasValue
            && string.Equals(file.Properties.GetValueOrDefault(HooshvareKnowledgeLibraryConsts.ContentHashProperty), contentHash, StringComparison.OrdinalIgnoreCase)
            && string.Equals(file.Properties.GetValueOrDefault(HooshvareKnowledgeLibraryConsts.ConverterVersionProperty), HooshvareKnowledgeLibraryConsts.ConverterVersion, StringComparison.Ordinal)
            && await FileStorage.FindAsync(derivedFileId.Value) != null;
    }

    public static string ComputeContentHash(byte[] content) =>
        Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

    protected virtual async Task<string?> ResolveFolderPathAsync(FileReferenceDto file)
    {
        if (!file.EntityId.HasValue)
        {
            return null;
        }

        var definition = await DefinitionRepository.FindAsync(file.EntityId.Value);
        return definition == null ? null : HooshvareKnowledgeFolderService.GetFolderPath(definition);
    }

    protected virtual async Task DeleteDerivedAsync(Guid originalFileId, Guid? derivedFileId)
    {
        if (!derivedFileId.HasValue)
        {
            return;
        }

        var current = await FileStorage.FindAsync(originalFileId);
        if (current != null && GetGuidProperty(current, HooshvareKnowledgeLibraryConsts.DerivedFileIdProperty) == derivedFileId)
        {
            await FileStorage.SetPropertiesAsync(originalFileId, new Dictionary<string, string?>
            {
                [HooshvareKnowledgeLibraryConsts.DerivedFileIdProperty] = null
            });
        }

        if (await FileStorage.FindAsync(derivedFileId.Value) != null)
        {
            await FileStorage.DeleteAsync(derivedFileId.Value);
        }
    }

    protected virtual Task SetStatusAsync(Guid fileId, HooshvareKnowledgeFileStatus status)
    {
        return FileStorage.SetPropertiesAsync(fileId, new Dictionary<string, string?>
        {
            [HooshvareKnowledgeLibraryConsts.StatusProperty] = status.ToString()
        });
    }

    public static bool IsLibraryOriginal(FileReferenceDto file, Guid hooshvareId) =>
        file.EntityId == hooshvareId
        && string.Equals(file.EntityType, HooshvareKnowledgeLibraryConsts.EntityType, StringComparison.Ordinal)
        && !file.Properties.ContainsKey(HooshvareKnowledgeLibraryConsts.DerivedFromFileIdProperty);

    public static bool IsTooLarge(long sizeInBytes, HooshvareKnowledgeOptions options) =>
        options.MaxFileSizeBytes > 0 && sizeInBytes > options.MaxFileSizeBytes;

    public static Guid? GetGuidProperty(FileReferenceDto file, string name) =>
        file.Properties.TryGetValue(name, out var raw) && Guid.TryParse(raw, out var value) ? value : null;
}
