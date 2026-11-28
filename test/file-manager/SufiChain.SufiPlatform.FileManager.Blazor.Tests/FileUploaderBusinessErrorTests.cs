using System.Collections;
using System.Reflection;
using Bunit;
using Microsoft.JSInterop;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.FileManager.Blazor.Components.Upload;
using SufiChain.SufiPlatform.FileManager.Blazor.Services;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.Localization;
using SufiChain.SufiPlatform.FileManager.Uploads;
using SufiChain.SufiPlatform.UI.Notifications;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Tests;

/// <summary>FM-20. A business-error body is shown on the row, not the generic retry text.</summary>
public class FileUploaderBusinessErrorTests : BunitContext
{
    private const string QuotaMessage = "سهمیه فضای ذخیره‌سازی پر شده است.";
    private readonly IUiNotificationService _notify = Substitute.For<IUiNotificationService>();

    public FileUploaderBusinessErrorTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiFileManagerResource>>(new KeyLocalizer<SufiFileManagerResource>());
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton(Substitute.For<IConfiguration>());
        Services.AddSingleton(Substitute.For<IFileItemAppService>());
        var structures = Substitute.For<IFileStructureAppService>();
        structures.GetByKeyAsync(Arg.Any<string>()).Returns(new FileStructureDto { IsMultiple = true });
        Services.AddSingleton(structures);
        Services.AddSingleton(Substitute.For<IFileUploadAccessTokenProvider>());
        _notify.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiNotificationOptions>?>()).Returns(Task.CompletedTask);
        _notify.WarnAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiNotificationOptions>?>()).Returns(Task.CompletedTask);
        _notify.ErrorAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiNotificationOptions>?>()).Returns(Task.CompletedTask);
        _notify.InfoAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiNotificationOptions>?>()).Returns(Task.CompletedTask);
        Services.AddSingleton(_notify);
        Services.AddSingleton<FileManagerJsInterop, DisposableFileManagerJsInterop>();
    }

    [Fact]
    public async Task FileUploader_BusinessError_ShowsServerMessage()
    {
        var cut = Render<FileUploader>(p => p.Add(x => x.ShowStorageQuota, false));
        var rowId = AddRow(cut.Instance);

        await cut.InvokeAsync(() => cut.Instance.OnUploadComplete(rowId, new JsUploadResult
        {
            Success = false,
            Error = QuotaMessage
        }));

        cut.Markup.ShouldContain(QuotaMessage);
        cut.Markup.ShouldNotContain("UploadFailed");
    }

    [Fact]
    public async Task AssetManager_NonAdmin_NoStructureToasts()
    {
        var structures = Substitute.For<IFileStructureAppService>();
        structures.GetUploadOptionsAsync()
            .Returns<List<FileStructureUploadOptionDto>>(_ => throw new AbpAuthorizationException("structures"));
        structures.GetByKeyAsync(Arg.Any<string>())
            .Returns<FileStructureDto>(_ => throw new AbpAuthorizationException("structures"));
        Services.AddSingleton(structures);

        var cut = Render<FileUploader>(p => p
            .Add(x => x.ShowStorageQuota, false)
            .Add(x => x.ShowStructureSelector, true)
            .Add(x => x.StructureKey, "general"));
        await cut.WaitForStateAsync(() => cut.Markup.Contains("fm-uploader") || cut.Markup.Length > 0);

        cut.Markup.ShouldNotContain("FailedToLoadStructures");
        await _notify.DidNotReceive().ErrorAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiNotificationOptions>?>());
        await _notify.DidNotReceive().WarnAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiNotificationOptions>?>());
    }

    private static int AddRow(FileUploader uploader)
    {
        var tracker = typeof(FileUploader).GetField("_rows", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(uploader)!;
        var rowType = typeof(FileUploader).GetNestedType("UploadingFile", BindingFlags.NonPublic)!;
        var row = Activator.CreateInstance(rowType)!;
        rowType.GetProperty("FileName")!.SetValue(row, "note.txt");
        var listType = typeof(List<>).MakeGenericType(rowType);
        var list = (IList)Activator.CreateInstance(listType)!;
        list.Add(row);
        return (int)typeof(UploadRowTracker<>).MakeGenericType(rowType)
            .GetMethod("AddBatch")!
            .Invoke(tracker, new[] { list })!;
    }

    private sealed class DisposableFileManagerJsInterop : FileManagerJsInterop, IDisposable
    {
        public DisposableFileManagerJsInterop(IJSRuntime jsRuntime, IConfiguration configuration)
            : base(jsRuntime, configuration)
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer<SufiFileManagerResource>();
        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer<SufiFileManagerResource>();
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] =>
            new(name, arguments.Length == 0 ? name : string.Join(" ", arguments));
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
