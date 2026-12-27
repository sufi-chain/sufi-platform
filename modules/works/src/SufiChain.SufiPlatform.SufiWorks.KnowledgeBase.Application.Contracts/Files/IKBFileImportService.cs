using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;

public interface IKBFileImportService : IApplicationService
{
    Task<KBImportedFileDto> ImportFileAsync(KBFileImportInput input);

    Task<string> ConvertToMarkdownAsync(Guid fileId);
}
