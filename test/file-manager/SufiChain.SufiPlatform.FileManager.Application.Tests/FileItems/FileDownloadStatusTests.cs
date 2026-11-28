using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.Controllers;
using SufiChain.SufiPlatform.FileManager.FileItems;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager;

public class FileDownloadStatusTests
{
    [Fact]
    public async Task Download_AnonymousWithoutToken_Returns401_NotRedirect()
    {
        var result = await DownloadAsync(authenticated: false);

        result.ShouldBeOfType<StatusCodeResult>().StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        result.ShouldNotBeOfType<RedirectResult>();
        result.ShouldNotBeOfType<ForbidResult>();
    }

    [Fact]
    public async Task Download_AuthenticatedWithoutAccess_Returns403()
    {
        var result = await DownloadAsync(authenticated: true);

        result.ShouldBeOfType<StatusCodeResult>().StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        result.ShouldNotBeOfType<RedirectResult>();
    }

    private static async Task<IActionResult> DownloadAsync(bool authenticated)
    {
        var id = Guid.NewGuid();
        var files = Substitute.For<IFileItemAppService>();
        files.GetDownloadContentAsync(id, null).Returns(new FileContentResultDto { IsForbidden = true });
        var controller = new FileItemController(
            files,
            Options.Create(new FileManagerOptions()),
            NullLogger<FileItemController>.Instance);
        var http = new DefaultHttpContext();
        if (authenticated)
        {
            http.User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, "agent") },
                authenticationType: "Test"));
        }

        controller.ControllerContext = new ControllerContext { HttpContext = http };
        return await controller.DownloadAsync(id, token: null);
    }
}
