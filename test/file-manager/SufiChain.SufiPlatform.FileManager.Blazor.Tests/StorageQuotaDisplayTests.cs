using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.FileManager.Features;
using SufiChain.SufiPlatform.FileManager.Blazor.Components.Common;
using SufiChain.SufiPlatform.FileManager.Blazor.Helpers;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Tests;

/// <summary>FM-20. Small usage stays visible, and 100 MiB reads as 100 MB.</summary>
public class StorageQuotaDisplayTests : BunitContext
{
    public StorageQuotaDisplayTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiFileManagerResource>>(new KeyLocalizer<SufiFileManagerResource>());
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
    }

    [Fact]
    public void ByteFormatter_154Bytes_Shows154B()
    {
        FileManagerHelpers.FormatFileSize(154).ShouldBe("154 B");
    }

    [Fact]
    public void ByteFormatter_100MiB_Shows100MB()
    {
        FileManagerHelpers.FormatFileSize(104857600).ShouldBe("100 MB");
    }

    [Fact]
    public void FeatureDefault_StorageMaxBytes_Is100MiB()
    {
        SufiFileManagerFeatures.Storage.DefaultMaxBytes.ShouldBe("104857600");
    }

    [Fact]
    public void StorageQuotaMeter_SmallUsage_NotZero()
    {
        var cut = Render<StorageQuotaMeter>(p => p.Add(x => x.Quota, new StorageQuotaDto
        {
            UsedBytes = 154,
            LimitBytes = 104857600,
            AvailableBytes = 104857600 - 154
        }));

        cut.Markup.ShouldContain("154 B");
        cut.Markup.ShouldContain("100 MB");
        cut.Markup.ShouldNotContain("Megabytes");
        cut.Markup.ShouldNotContain("95.37");
    }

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
