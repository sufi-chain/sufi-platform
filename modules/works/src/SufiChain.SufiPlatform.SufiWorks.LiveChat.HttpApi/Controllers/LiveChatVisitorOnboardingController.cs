using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Controllers;

[Area(LiveChatRemoteServiceConsts.ModuleName)]
[Route("api/admin/livechat/visitor-onboarding")]
[Authorize(LiveChatPermissions.Sessions.Manage)]
public class LiveChatVisitorOnboardingController : LiveChatController, ILiveChatVisitorOnboardingAppService
{
    private readonly ILiveChatVisitorOnboardingAppService _onboardingAppService;

    public LiveChatVisitorOnboardingController(ILiveChatVisitorOnboardingAppService onboardingAppService)
    {
        _onboardingAppService = onboardingAppService;
    }

    [HttpGet("session/{sessionProfileId}/contact")]
    public virtual Task<LiveChatCrmInvitationContextDto?> GetSessionContactAsync(Guid sessionProfileId)
        => _onboardingAppService.GetSessionContactAsync(sessionProfileId);

    [HttpPost("session/{sessionProfileId}/invite")]
    public virtual Task SendInvitationAsync(Guid sessionProfileId)
        => _onboardingAppService.SendInvitationAsync(sessionProfileId);

    [HttpPost("create-user")]
    public virtual Task<LiveChatCrmCreateUserResultDto> CreateUserAndSendCredentialsAsync(
        [FromBody] CreateLiveChatSessionUserInput input)
        => _onboardingAppService.CreateUserAndSendCredentialsAsync(input);
}
