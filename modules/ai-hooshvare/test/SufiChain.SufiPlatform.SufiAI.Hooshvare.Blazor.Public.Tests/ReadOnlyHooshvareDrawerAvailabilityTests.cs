using System.Globalization;
using Bunit;
using Bunit.JSInterop;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>
/// HV-32 / V296: a disabled hooshvare must not keep its dock button on the host page.
/// The catalog is asked while the drawer is still closed.
/// </summary>
public class ReadOnlyHooshvareDrawerAvailabilityTests : BunitContext
{
    public ReadOnlyHooshvareDrawerAvailabilityTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IStringLocalizerFactory>(new TestLocalizerFactory());
        Services.AddSingleton<IHooshvareRuntimeAppService>(new Runtime());
        ComponentFactories.AddStub<HooshvareChatWidget>(parameters =>
            parameters.Get(component => component.IsAvailable)
                ? "<button id=\"dock-launcher\"></button>"
                : "<div id=\"dock-hidden\"></div>");
    }

    [Fact]
    public void Disabled_hooshvare_hides_the_dock_before_it_is_opened()
    {
        var catalog = new Catalog { Enabled = false };
        Services.AddSingleton<IHooshvareCatalogAppService>(catalog);

        var cut = Render<ReadOnlyHooshvareDrawer>(parameters => parameters
            .Add(component => component.HooshvareKey, "SufiMenus:Designer")
            .Add(component => component.Open, false)
            .Add(component => component.Title, "Menu Designer"));

        Assert.Equal(1, catalog.Calls);
        Assert.NotNull(cut.Find("#dock-hidden"));
        Assert.Empty(cut.FindAll("#dock-launcher"));
    }

    [Fact]
    public void Enabled_hooshvare_keeps_the_dock_while_the_drawer_is_closed()
    {
        var catalog = new Catalog { Enabled = true };
        Services.AddSingleton<IHooshvareCatalogAppService>(catalog);

        var cut = Render<ReadOnlyHooshvareDrawer>(parameters => parameters
            .Add(component => component.HooshvareKey, "SufiMenus:Designer")
            .Add(component => component.Open, false)
            .Add(component => component.Title, "Menu Designer"));

        Assert.Equal(1, catalog.Calls);
        Assert.NotNull(cut.Find("#dock-launcher"));
        Assert.Empty(cut.FindAll("#dock-hidden"));
    }

    private sealed class Catalog : IHooshvareCatalogAppService
    {
        public bool Enabled { get; init; }

        public int Calls { get; private set; }

        public Task<HooshvareCatalogItemDto> GetByKeyAsync(string key)
        {
            Calls++;
            if (!Enabled)
            {
                throw new InvalidOperationException("disabled");
            }

            return Task.FromResult(new HooshvareCatalogItemDto
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Key = key,
                DisplayName = "Menu Designer",
                WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                WorkspaceName = "Workspace"
            });
        }

        public Task<HooshvareCatalogItemDto> GetAsync(Guid id) => throw new NotSupportedException();

        public Task<HooshvareCatalogItemDto> FindExistingAsync(Guid id) => throw new NotSupportedException();

        public Task<List<HooshvareCatalogItemDto>> GetListAsync(GetHooshvareCatalogInput input) =>
            throw new NotSupportedException();
    }

    private sealed class Runtime : IHooshvareRuntimeAppService
    {
        public Task<HooshvareRuntimeResultDto> SendAsync(
            HooshvareRuntimeRequestDto input,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<HooshvareRuntimeResultDto> CompleteAgentTurnAsync(
            ChatAgentDirectTurnRequestDto input,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<HooshvareRuntimeResultDto> StreamAsync(
            HooshvareRuntimeRequestDto input,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class TestLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new TestLocalizer();

        public IStringLocalizer Create(string baseName, string location) => new TestLocalizer();
    }

    private sealed class TestLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(CultureInfo.InvariantCulture, name, arguments));

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
