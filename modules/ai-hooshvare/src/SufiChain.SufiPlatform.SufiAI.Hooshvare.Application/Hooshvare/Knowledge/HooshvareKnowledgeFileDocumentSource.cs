using System.Text.RegularExpressions;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;

/// <summary>
/// Serves <see cref="HooshvareRagSourceNames.HooshvareKnowledgeBase"/> documents. The document id is the original
/// file id; the content is always Markdown (the original when it is Markdown, otherwise the derived file).
/// </summary>
// ABP only auto-exposes interfaces whose name matches the class suffix; this does not.
[ExposeServices(typeof(ISufiAIDocumentSource))]
public class HooshvareKnowledgeFileDocumentSource : ISufiAIDocumentSource, ITransientDependency
{
    protected IHooshvareDefinitionRepository DefinitionRepository { get; }

    protected IFileStorageTrustedService FileStorage { get; }

    public HooshvareKnowledgeFileDocumentSource(
        IHooshvareDefinitionRepository definitionRepository,
        IFileStorageTrustedService fileStorage)
    {
        DefinitionRepository = definitionRepository;
        FileStorage = fileStorage;
    }

    public virtual string SourceName => HooshvareRagSourceNames.HooshvareKnowledgeBase;

    public virtual async Task<List<SufiAIDocumentChunk>> SearchAsync(
        string? query = null,
        int maxResults = 100,
        CancellationToken cancellationToken = default)
    {
        var documents = new List<SufiAIDocumentChunk>();
        foreach (var file in await GetLibraryOriginalsAsync(cancellationToken))
        {
            if (documents.Count >= maxResults)
            {
                break;
            }

            var document = await BuildDocumentAsync(file);
            if (document != null
                && (string.IsNullOrWhiteSpace(query)
                    || document.Content.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || file.FileName.Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                documents.Add(document);
            }
        }

        return documents;
    }

    public virtual async Task<SufiAIDocumentChunk?> GetByIdAsync(
        string documentId,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(documentId, out var fileId))
        {
            return null;
        }

        var file = await FileStorage.FindAsync(fileId);
        if (file?.EntityId == null || !HooshvareKnowledgeIndexer.IsLibraryOriginal(file, file.EntityId.Value))
        {
            return null;
        }

        return await BuildDocumentAsync(file);
    }

    public virtual async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
    {
        return (await GetLibraryOriginalsAsync(cancellationToken)).Count;
    }

    protected virtual async Task<List<FileReferenceDto>> GetLibraryOriginalsAsync(CancellationToken cancellationToken)
    {
        var definitions = await DefinitionRepository.GetListAsync(cancellationToken: cancellationToken);
        var files = new List<FileReferenceDto>();
        foreach (var definition in definitions.Where(d => HooshvareRagSourceNames.IsHooshvareKnowledgeBase(d.RuntimeOptions?.RagSourceName)))
        {
            var owned = await FileStorage.GetListByEntityAsync(
                HooshvareKnowledgeLibraryConsts.EntityType,
                definition.Id,
                HooshvareKnowledgeLibraryConsts.StructureKey);
            files.AddRange(owned.Where(file => HooshvareKnowledgeIndexer.IsLibraryOriginal(file, definition.Id)));
        }

        return files;
    }

    protected virtual async Task<SufiAIDocumentChunk?> BuildDocumentAsync(FileReferenceDto file)
    {
        var markdownFileId = HooshvareKnowledgeLibraryConsts.IsMarkdown(file.FileName)
            ? file.Id
            : HooshvareKnowledgeIndexer.GetGuidProperty(file, HooshvareKnowledgeLibraryConsts.DerivedFileIdProperty);
        if (!markdownFileId.HasValue || await FileStorage.FindAsync(markdownFileId.Value) == null)
        {
            return null;
        }

        var bytes = (await FileStorage.GetContentAsync(markdownFileId.Value)).Content;
        var markdown = PersianTextNormalizer.Normalize(HooshvareTextDecoder.Decode(bytes));
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return null;
        }

        var title = ExtractTitle(markdown) ?? Path.GetFileNameWithoutExtension(file.FileName);
        var hooshvareId = file.EntityId!.Value.ToString("D");
        var fileId = file.Id.ToString("D");

        return new SufiAIDocumentChunk
        {
            Id = fileId,
            SourceName = SourceName,
            SourceId = fileId,
            Content = markdown,
            CreatedAt = file.CreationTime ?? DateTime.MinValue,
            Metadata = new Dictionary<string, object>
            {
                [HooshvareKnowledgeLibraryConsts.HooshvareIdMetadataKey] = hooshvareId,
                [HooshvareKnowledgeLibraryConsts.FileIdMetadataKey] = fileId,
                ["tenantId"] = file.TenantId?.ToString("D") ?? string.Empty,
                ["fileName"] = file.FileName,
                ["mimeType"] = file.MimeType,
                ["markdownFileId"] = markdownFileId.Value.ToString("D"),
                ["title"] = title,
                ["chunkTitle"] = title,
                ["citationLabel"] = file.FileName,
                ["headingHierarchy"] = ExtractHeadingHierarchy(markdown)
            }
        };
    }

    protected virtual string? ExtractTitle(string markdown)
    {
        var match = Regex.Match(markdown, @"^\s{0,3}#\s+(.+)$", RegexOptions.Multiline);
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    protected virtual List<string> ExtractHeadingHierarchy(string markdown)
    {
        return Regex.Matches(markdown, @"^\s{0,3}#{1,6}\s+(.+)$", RegexOptions.Multiline)
            .Select(match => match.Groups[1].Value.Trim())
            .Where(heading => heading.Length > 0)
            .ToList();
    }
}
