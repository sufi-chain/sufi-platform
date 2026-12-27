using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Controllers;

[Area(LiveChatRemoteServiceConsts.ModuleName)]
[Route("api/admin/livechat/inboxes")]
public class LiveChatInboxController : LiveChatController, ILiveChatInboxAppService
{
    private readonly ILiveChatInboxAppService _inboxAppService;

    public LiveChatInboxController(ILiveChatInboxAppService inboxAppService)
    {
        _inboxAppService = inboxAppService;
    }

    [HttpGet("{id}")]
    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual Task<LiveChatInboxConfigDto> GetAsync(Guid id)
        => _inboxAppService.GetAsync(id);

    [HttpGet]
    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual Task<PagedResultDto<LiveChatInboxConfigDto>> GetListAsync([FromQuery] GetLiveChatInboxesInput input)
        => _inboxAppService.GetListAsync(input);

    [HttpGet("by-project/{projectId}")]
    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual Task<ListResultDto<LiveChatInboxConfigDto>> GetListByProjectAsync(Guid projectId, [FromQuery] bool includeInactive = false)
        => _inboxAppService.GetListByProjectAsync(projectId, includeInactive);

    [HttpPost]
    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual Task<LiveChatInboxConfigDto> CreateAsync([FromBody] CreateLiveChatInboxInput input)
        => _inboxAppService.CreateAsync(input);

    [HttpPut("{id}")]
    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual Task<LiveChatInboxConfigDto> UpdateAsync(Guid id, [FromBody] UpdateLiveChatInboxInput input)
        => _inboxAppService.UpdateAsync(id, input);

    [HttpDelete("{id}")]
    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual Task DeleteAsync(Guid id)
        => _inboxAppService.DeleteAsync(id);

    [HttpPost("{id}/rotate-token")]
    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual Task<LiveChatInboxConfigDto> RotateEmbedTokenAsync(Guid id)
        => _inboxAppService.RotateEmbedTokenAsync(id);

    [HttpGet("published-intake-forms")]
    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual Task<ListResultDto<LiveChatPublishedIntakeFormDto>> GetPublishedIntakeFormsAsync()
        => _inboxAppService.GetPublishedIntakeFormsAsync();

    [HttpGet("default-choices")]
    [Authorize(SufiChain.SufiPlatform.SufiWorks.Permissions.HelpDeskPermissions.Settings.Manage)]
    public virtual Task<ListResultDto<LiveChatDefaultInboxChoiceDto>> GetDefaultInboxChoicesAsync()
        => _inboxAppService.GetDefaultInboxChoicesAsync();
}
