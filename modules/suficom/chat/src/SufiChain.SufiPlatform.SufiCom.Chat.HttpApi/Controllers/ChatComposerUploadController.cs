using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.FileManager;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Controllers;

[Area(ChatRemoteServiceConsts.ModuleName)]
[Route("api/chat/composer/upload")]
[TypeFilter(typeof(ChatClientErrorMvcFilter))]
public class ChatComposerUploadController : ChatController, IChatComposerUploadAppService
{
    private readonly IChatComposerUploadAppService _uploadAppService;

    public ChatComposerUploadController(IChatComposerUploadAppService uploadAppService)
    {
        _uploadAppService = uploadAppService;
    }

    [HttpPost]
    [Authorize(ChatPermissions.Messages.Send)]
    public virtual Task<FileReferenceDto> UploadAsync([FromBody] ChatComposerUploadInput input)
    {
        return _uploadAppService.UploadAsync(input);
    }

    [HttpPost]
    [Route("transcribe")]
    [Authorize(ChatPermissions.Messages.Send)]
    public virtual Task<ChatComposerTranscribeResultDto> TranscribeAsync([FromBody] ChatComposerTranscribeInput input)
    {
        return _uploadAppService.TranscribeAsync(input);
    }
}
