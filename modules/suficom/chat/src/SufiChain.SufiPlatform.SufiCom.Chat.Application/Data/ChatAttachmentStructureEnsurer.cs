using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.SufiCom.Chat.Configuration;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Data;

/// <summary>
/// Inserts the ChatAttachments file structure into the current tenant database when it is missing.
/// Visitor upload calls this so an existing tenant does not have to wait for another migrator run.
/// </summary>
public class ChatAttachmentStructureEnsurer : ITransientDependency
{
    public const string StructureKey = ChatFileStructureKeys.Attachments;

    private readonly IFileStructureRepository _fileStructureRepository;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ChatOptions _chatOptions;
    private readonly FileManagerOptions _fileManagerOptions;
    private readonly ILogger<ChatAttachmentStructureEnsurer> _logger;

    public ChatAttachmentStructureEnsurer(
        IFileStructureRepository fileStructureRepository,
        IGuidGenerator guidGenerator,
        IOptions<ChatOptions> chatOptions,
        IOptions<FileManagerOptions> fileManagerOptions,
        ILogger<ChatAttachmentStructureEnsurer> logger)
    {
        _fileStructureRepository = fileStructureRepository;
        _guidGenerator = guidGenerator;
        _chatOptions = chatOptions.Value;
        _fileManagerOptions = fileManagerOptions.Value;
        _logger = logger;
    }

    public virtual async Task EnsureAsync(CancellationToken cancellationToken = default)
    {
        if (await _fileStructureRepository.FindByKeyAsync(StructureKey, cancellationToken) != null)
        {
            return;
        }

        if (_fileManagerOptions.Structures.All(structure => structure.Key != StructureKey))
        {
            _chatOptions.AddDefaultFileStructure(_fileManagerOptions);
        }

        var config = _fileManagerOptions.Structures.FirstOrDefault(structure => structure.Key == StructureKey);
        if (config == null)
        {
            _logger.LogWarning("Chat attachments file structure configuration was not found.");
            return;
        }

        var entity = new FileStructure(
            _guidGenerator.Create(),
            config.Key,
            config.DisplayName,
            config.AllowedFileTypes,
            config.AllowedExtensions,
            config.AllowedMimeTypes,
            config.MaxFileSize)
        {
            Description = config.Description,
            MinImageWidth = config.MinImageWidth,
            MinImageHeight = config.MinImageHeight,
            MaxImageWidth = config.MaxImageWidth,
            MaxImageHeight = config.MaxImageHeight,
            IsMultiple = config.IsMultiple,
            MaxCount = config.MaxCount,
            IsRequired = config.IsRequired,
            GenerateThumbnail = config.GenerateThumbnail,
            ThumbnailWidth = config.ThumbnailWidth,
            ThumbnailHeight = config.ThumbnailHeight,
            EnableWebPConversion = config.EnableWebPConversion,
            WebPQuality = config.WebPQuality,
            StorageProvider = config.StorageProvider,
            IsPublicAccess = config.IsPublicAccess,
            BaseUrl = config.BaseUrl,
            ResizeLargeImages = config.ResizeLargeImages
        };

        try
        {
            await _fileStructureRepository.InsertAsync(entity, autoSave: true, cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (await _fileStructureRepository.FindByKeyAsync(StructureKey, cancellationToken) != null)
            {
                return;
            }

            _logger.LogWarning(ex, "Chat file structure '{StructureKey}' could not be created.", StructureKey);
            throw;
        }

        _logger.LogInformation("Ensured chat file structure '{StructureKey}' with ID {Id}.", StructureKey, entity.Id);
    }
}
