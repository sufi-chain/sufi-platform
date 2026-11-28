using System.IO;
using System.Text.Json;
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
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Http;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager;

/// <summary>FM-20. A quota refusal is a business error, not HTTP 500.</summary>
public class FileUploadBusinessErrorTests
{
    private const string QuotaMessage = "سهمیه فضای ذخیره‌سازی پر شده است.";

    [Fact]
    public async Task UploadStream_QuotaExceeded_Returns403WithCode060001AndLocalizedMessage()
    {
        var body = await UploadAsync(stream: true, new BusinessException(FileManagerErrorCodes.StorageQuotaExceeded));

        body.Status.ShouldBe(StatusCodes.Status403Forbidden);
        body.Code.ShouldContain("060001");
        body.Message.ShouldBe(QuotaMessage);
    }

    [Fact]
    public async Task UploadForm_QuotaExceeded_SameShape()
    {
        var body = await UploadAsync(stream: false, new BusinessException(FileManagerErrorCodes.StorageQuotaExceeded));

        body.Status.ShouldBe(StatusCodes.Status403Forbidden);
        body.Code.ShouldContain("060001");
        body.Message.ShouldBe(QuotaMessage);
    }

    [Fact]
    public async Task Upload_UnexpectedError_Still500UploadFailed()
    {
        var body = await UploadAsync(stream: true, new InvalidOperationException("disk"));

        body.Status.ShouldBe(StatusCodes.Status500InternalServerError);
        body.Message.ShouldBe("UploadFailed");
        body.Code.ShouldBeNull();
    }

    private static async Task<(int Status, string? Message, string? Code)> UploadAsync(bool stream, Exception error)
    {
        var files = Substitute.For<IFileItemAppService>();
        files.ValidateUploadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<long>())
            .Returns(new UploadValidationResult { IsValid = true });
        if (stream)
        {
            files.UploadStreamAsync(Arg.Any<UploadFileStreamInput>()).Returns<FileItemDto>(_ => throw error);
        }
        else
        {
            files.UploadAsync(Arg.Any<UploadFileInput>()).Returns<FileItemDto>(_ => throw error);
        }

        var converter = Substitute.For<IExceptionToErrorInfoConverter>();
        converter.Convert(Arg.Any<Exception>(), Arg.Any<System.Action<AbpExceptionHandlingOptions>?>())
            .Returns(call =>
            {
                var business = call.Arg<Exception>() as BusinessException;
                return new RemoteServiceErrorInfo(QuotaMessage) { Code = business?.Code };
            });
        var finder = Substitute.For<IHttpExceptionStatusCodeFinder>();
        finder.GetStatusCode(Arg.Any<HttpContext>(), Arg.Any<Exception>()).Returns(System.Net.HttpStatusCode.Forbidden);

        var controller = new FileItemController(
            files,
            Options.Create(new FileManagerOptions { MaxUploadFileSizeMB = 10, MaxInMemoryFileSizeMB = 10 }),
            NullLogger<FileItemController>.Instance,
            converter,
            finder)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var request = new UploadFileFormRequest { File = TextFile("note.txt", "text/plain", "hello") };
        var result = stream
            ? await controller.UploadStreamAsync(request)
            : await controller.UploadFromFormAsync(request);
        var status = result.ShouldBeOfType<ObjectResult>();
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(status.Value));
        var errorNode = doc.RootElement.GetProperty("error");
        return (
            status.StatusCode ?? 0,
            errorNode.GetProperty("message").GetString(),
            errorNode.TryGetProperty("code", out var code) ? code.GetString() : null);
    }

    private static FormFile TextFile(string fileName, string contentType, string content)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", fileName)
        {
            Headers = new HeaderDictionary()
        };
        file.ContentType = contentType;
        return file;
    }
}
