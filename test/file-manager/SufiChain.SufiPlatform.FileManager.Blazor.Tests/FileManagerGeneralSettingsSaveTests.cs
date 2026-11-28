using System.Reflection;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.FileManager.Blazor.Settings;
using SufiChain.SufiPlatform.FileManager.Localization;
using SufiChain.SufiPlatform.FileManager.Settings;
using SufiChain.SufiPlatform.UI.Notifications;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Tests;

/// <summary>
/// FM-20. Saving File Manager settings keeps the value and does not raise an unhandled exception.
/// The Demo banner was not reproducible at dev; the dirty-check and tag/number handlers stay inside try/catch.
/// </summary>
public class FileManagerGeneralSettingsSaveTests : BunitContext
{
    private readonly IFileManagerSettingsAppService _settings = Substitute.For<IFileManagerSettingsAppService>();
    private FileManagerGeneralSettingsDto? _saved;

    public FileManagerGeneralSettingsSaveTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiFileManagerResource>>(new KeyLocalizer<SufiFileManagerResource>());
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        var notify = Substitute.For<IUiNotificationService>();
        notify.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiNotificationOptions>?>())
            .Returns(Task.CompletedTask);
        Services.AddSingleton(notify);
        _settings.GetGeneralSettingsAsync().Returns(new FileManagerGeneralSettingsDto
        {
            MaxFileSizeBytes = 2 * 1024 * 1024,
            WebPQuality = 80,
            ThumbnailWidth = 200,
            ThumbnailHeight = 200,
            MaxImageWidth = 1920,
            MaxImageHeight = 1080,
            AutoDeleteTempMediaAfterDays = 7
        });
        _settings.UpdateGeneralSettingsAsync(Arg.Do<FileManagerGeneralSettingsDto>(dto => _saved = dto))
            .Returns(Task.CompletedTask);
        Services.AddSingleton(_settings);
    }

    [Fact]
    public async Task FileManagerGeneralSettings_Save_NoUnhandledException()
    {
        var cut = Render<FileManagerGeneralSettingsGroup>();
        await cut.WaitForStateAsync(() => cut.Markup.Contains("sb-number-field"));

        MaxFileSize(cut).SetValue(cut.Instance, 12L);
        await cut.InvokeAsync(() => cut.Instance.SaveAsync());

        _saved.ShouldNotBeNull();
        _saved!.MaxFileSizeBytes.ShouldBe(12L * 1024 * 1024);
        cut.Markup.ShouldContain("sb-number-field");
        cut.Markup.ShouldContain("sb-tag-input");
    }

    [Fact]
    public async Task ObserveThrow_DoesNotEscape()
    {
        var cut = Render<FileManagerGeneralSettingsGroup>();
        await cut.WaitForStateAsync(() => cut.Markup.Contains("sb-number-field"));
        MaxFileSize(cut).SetValue(cut.Instance, 9L);
        cut.Instance.EditStateChanged += () => throw new InvalidOperationException("settings banner");

        Should.NotThrow(() => cut.Render());
    }

    private static FieldInfo MaxFileSize(IRenderedComponent<FileManagerGeneralSettingsGroup> cut) =>
        typeof(FileManagerGeneralSettingsGroup).GetField(
            "_maxFileSizeMegabytes",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer<SufiFileManagerResource>();
        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer<SufiFileManagerResource>();
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
