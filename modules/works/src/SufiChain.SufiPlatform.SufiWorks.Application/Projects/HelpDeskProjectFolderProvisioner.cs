using SufiChain.SufiPlatform.FileManager;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public interface IHelpDeskProjectFolderProvisioner
{
    Task EnsureAsync(string projectKey, CancellationToken cancellationToken = default);
}

/// <summary>
/// Creates the project's private ticket folder and public knowledge-base folder.
/// The key is the directory name under each structure.
/// </summary>
public class HelpDeskProjectFolderProvisioner : IHelpDeskProjectFolderProvisioner, ITransientDependency
{
    private readonly IFileStorageTrustedService _files;

    public HelpDeskProjectFolderProvisioner(IFileStorageTrustedService files)
    {
        _files = files;
    }

    public virtual async Task EnsureAsync(string projectKey, CancellationToken cancellationToken = default)
    {
        var key = HelpDeskProjectKeyNormalizer.Normalize(projectKey);
        await _files.EnsureFolderAsync(new FileFolderEnsureRequest
        {
            StructureKey = HelpDeskConsts.TicketAttachmentStructureKey,
            Path = HelpDeskConsts.ProjectTicketFolderPath(key),
            Name = key
        });
        await _files.EnsureFolderAsync(new FileFolderEnsureRequest
        {
            StructureKey = HelpDeskConsts.AttachmentStructureKey,
            Path = HelpDeskConsts.ProjectArticleFolderPath(key),
            Name = key
        });
    }
}
