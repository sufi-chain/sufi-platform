namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareKnowledgeLibraryDto
{
    public Guid HooshvareId { get; set; }

    public string StructureKey { get; set; } = HooshvareKnowledgeLibraryConsts.StructureKey;

    public string FolderPath { get; set; } = string.Empty;

    public string EntityType { get; set; } = HooshvareKnowledgeLibraryConsts.EntityType;

    public string AcceptedExtensions { get; set; } = HooshvareKnowledgeLibraryConsts.AcceptAttribute;

    /// <summary>False when no RAG provider is installed; uploads are stored but not indexed.</summary>
    public bool IsRagAvailable { get; set; }

    /// <summary>Cost limits from <see cref="HooshvareKnowledgeOptions"/>, shown as an upload hint.</summary>
    public long MaxFileSizeBytes { get; set; }

    public int MaxVisionPagesPerPdf { get; set; }

    public int MaxVisionImagesPerDocument { get; set; }

    public List<HooshvareKnowledgeFileDto> Files { get; set; } = new();
}

public class HooshvareKnowledgeFileDto
{
    public Guid FileId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string MimeType { get; set; } = string.Empty;

    public long SizeInBytes { get; set; }

    public DateTime? CreationTime { get; set; }

    public HooshvareKnowledgeFileStatus Status { get; set; }

    /// <summary>Localization key of the last conversion or indexing error.</summary>
    public string? ErrorCode { get; set; }

    /// <summary>Argument for <see cref="ErrorCode"/> (for example the file extension).</summary>
    public string? ErrorData { get; set; }

    public Guid? DerivedFileId { get; set; }

    public int ChunkCount { get; set; }

    public DateTime? IndexedAt { get; set; }

    /// <summary>Tokens reported by the providers for the last conversion; null when never converted by a model.</summary>
    public long? ConversionTokens { get; set; }

    public int ConversionCalls { get; set; }

    /// <summary>PDF pages or Word images left untranscribed by the vision limits.</summary>
    public int SkippedParts { get; set; }
}

public class RegisterHooshvareKnowledgeUploadsInput
{
    public List<Guid> FileIds { get; set; } = new();
}
