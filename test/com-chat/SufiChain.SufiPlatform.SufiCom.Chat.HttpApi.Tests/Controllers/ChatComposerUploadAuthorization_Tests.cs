using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Controllers;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Controllers;

public class ChatComposerUploadAuthorization_Tests
{
    [Fact]
    public void Http_upload_allows_anonymous_visitors_and_transcribe_still_requires_sign_in()
    {
        var upload = typeof(ChatComposerUploadController).GetMethod(nameof(ChatComposerUploadController.UploadAsync));
        upload!.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).ShouldNotBeEmpty();
        upload.GetCustomAttributes<AuthorizeAttribute>(inherit: true).ShouldBeEmpty();

        var transcribe = typeof(ChatComposerUploadController).GetMethod(nameof(ChatComposerUploadController.TranscribeAsync));
        transcribe!.GetCustomAttributes<AuthorizeAttribute>(inherit: true).ShouldNotBeEmpty();
        transcribe.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).ShouldBeEmpty();
    }
}
