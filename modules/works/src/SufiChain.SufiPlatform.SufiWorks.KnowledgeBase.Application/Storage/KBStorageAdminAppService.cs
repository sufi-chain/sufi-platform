using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;

public class KBStorageAdminAppService : SufiApplicationService, IKBStorageAdminAppService
{
    private readonly KBStorageManager _storageManager;

    public KBStorageAdminAppService(KBStorageManager storageManager)
    {
        _storageManager = storageManager;
    }

    [Authorize(KnowledgeBasePermissions.Projects.ManageStorage)]
    public virtual async Task<KBStorageStatusDto> GetStatusAsync(Guid? projectId = null)
    {
        await EnsureStorageProjectAsync(projectId);
        return MapToDto(await _storageManager.GetStatusAsync(projectId));
    }

    [Authorize(KnowledgeBasePermissions.Projects.ManageStorage)]
    public virtual async Task<KBStorageStatusDto> CreateBranchAsync(CreateGitBranchInput input)
    {
        if (!input.ProjectId.HasValue)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageGitRepositoryInvalid);
        }

        await EnsureStorageProjectAsync(input.ProjectId);
        await _storageManager.CreateBranchAsync(input.ProjectId.Value, input.BranchName);
        return await GetStatusAsync(input.ProjectId);
    }

    [Authorize(KnowledgeBasePermissions.Projects.ManageStorage)]
    public virtual async Task<KBStorageStatusDto> CreateTagAsync(CreateGitTagInput input)
    {
        if (!input.ProjectId.HasValue)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.StorageGitRepositoryInvalid);
        }

        await EnsureStorageProjectAsync(input.ProjectId);
        await _storageManager.CreateTagAsync(input.ProjectId.Value, input.TagName, input.Message);
        return await GetStatusAsync(input.ProjectId);
    }

    protected virtual async Task EnsureStorageProjectAsync(Guid? projectId)
    {
        if (projectId.HasValue)
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
            return;
        }

        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        if (!scope.IsUnrestricted)
        {
            throw new AbpAuthorizationException(HelpDeskErrorCodes.ProjectAccessDenied, HelpDeskErrorCodes.ProjectAccessDenied);
        }
    }

    protected virtual KBStorageStatusDto MapToDto(KBStorageStatus status)
    {
        return new KBStorageStatusDto
        {
            StorageType = status.StorageType,
            RepositoryPath = status.RepositoryPath,
            RemoteUrl = status.RemoteUrl,
            CurrentBranch = status.CurrentBranch,
            AutoPush = status.AutoPush,
            IncludeMediaInGit = status.IncludeMediaInGit,
            IsRepositoryAvailable = status.IsRepositoryAvailable,
            IsDirty = status.IsDirty,
            HasConflicts = status.HasConflicts,
            HeadCommitHash = status.HeadCommitHash,
            LastCheckedTime = status.LastCheckedTime,
            Branches = status.Branches,
            Tags = status.Tags,
            Warnings = status.Warnings
        };
    }
}
