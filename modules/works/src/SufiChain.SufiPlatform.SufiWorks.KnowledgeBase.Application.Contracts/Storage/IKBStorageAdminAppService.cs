namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

public interface IKBStorageAdminAppService
{
    Task<KBStorageStatusDto> GetStatusAsync(Guid? projectId = null);

    Task<KBStorageStatusDto> CreateBranchAsync(CreateGitBranchInput input);

    Task<KBStorageStatusDto> CreateTagAsync(CreateGitTagInput input);
}
