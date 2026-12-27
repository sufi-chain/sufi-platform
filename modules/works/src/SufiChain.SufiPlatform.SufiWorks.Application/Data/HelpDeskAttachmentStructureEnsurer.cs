using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiWorks.Data;

/// <summary>
/// Inserts the HelpDeskAttachments file structure into the current tenant database when it is missing.
/// Seeding and ticket upload both call this so an existing tenant does not have to wait for a new migrator run.
/// </summary>
public class HelpDeskAttachmentStructureEnsurer : ITransientDependency
{
    private readonly IFileStructureRepository _fileStructureRepository;
    private readonly IGuidGenerator _guidGenerator;
    private readonly FileManagerOptions _fileManagerOptions;
    private readonly ILogger<HelpDeskAttachmentStructureEnsurer> _logger;

    public HelpDeskAttachmentStructureEnsurer(
        IFileStructureRepository fileStructureRepository,
        IGuidGenerator guidGenerator,
        IOptions<FileManagerOptions> fileManagerOptions,
        ILogger<HelpDeskAttachmentStructureEnsurer> logger)
    {
        _fileStructureRepository = fileStructureRepository;
        _guidGenerator = guidGenerator;
        _fileManagerOptions = fileManagerOptions.Value;
        _logger = logger;
    }

    public virtual Task EnsureAsync(CancellationToken cancellationToken = default)
        => EnsureKeyAsync(HelpDeskConsts.AttachmentStructureKey, cancellationToken);

    public virtual Task EnsureTicketAsync(CancellationToken cancellationToken = default)
        => EnsureKeyAsync(HelpDeskConsts.TicketAttachmentStructureKey, cancellationToken);

    protected virtual async Task EnsureKeyAsync(string key, CancellationToken cancellationToken)
    {
        if (await _fileStructureRepository.FindByKeyAsync(key, cancellationToken) != null)
        {
            return;
        }

        HelpDeskAttachmentStructureDefinition.Apply(_fileManagerOptions);
        var config = _fileManagerOptions.Structures.FirstOrDefault(x => x.Key == key);
        if (config == null)
        {
            _logger.LogWarning("Help desk attachment file structure configuration was not found.");
            return;
        }

        var entity = HelpDeskAttachmentStructureDefinition.CreateEntity(_guidGenerator.Create(), config);
        try
        {
            await _fileStructureRepository.InsertAsync(entity, autoSave: true, cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (await _fileStructureRepository.FindByKeyAsync(key, cancellationToken) != null)
            {
                return;
            }

            _logger.LogWarning(ex, "Help desk file structure '{StructureKey}' could not be created.", key);
            throw;
        }

        _logger.LogInformation("Ensured help desk file structure '{StructureKey}' with ID {Id}.", key, entity.Id);
    }
}
