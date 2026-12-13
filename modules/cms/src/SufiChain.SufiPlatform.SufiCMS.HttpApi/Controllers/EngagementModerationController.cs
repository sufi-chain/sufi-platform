using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route("api/cms/engagement")]
public class EngagementModerationController : SufiControllerBase, IEngagementModerationAppService
{
    private readonly IEngagementModerationAppService _service;

    public EngagementModerationController(IEngagementModerationAppService service)
    {
        _service = service;
    }

    [HttpGet("comments/pending")]
    public virtual Task<List<CommentDto>> GetPendingCommentsAsync()
        => _service.GetPendingCommentsAsync();

    [HttpGet("comments")]
    public virtual Task<PagedResultDto<CommentDto>> GetCommentsAsync(GetCommentsInput input)
        => _service.GetCommentsAsync(input);

    [HttpPut("comments/{id}/moderate")]
    public virtual Task<CommentDto> ModerateCommentAsync(Guid id, ModerateCommentDto input)
        => _service.ModerateCommentAsync(id, input);

    [HttpDelete("comments/{id}")]
    public virtual Task DeleteCommentAsync(Guid id)
        => _service.DeleteCommentAsync(id);
}
