using NSubstitute;
using Shouldly;
using Volo.Abp.Domain.Entities;
using Xunit;

namespace SufiChain.SufiPlatform.Users;

public class UserLookupAppServiceTests
{
    [Fact]
    public async Task GetAsync_maps_the_external_user()
    {
        var id = Guid.NewGuid();
        var provider = Substitute.For<IExternalUserLookupServiceProvider>();
        provider.FindByIdAsync(id, Arg.Any<CancellationToken>())
            .Returns(new UserData(id, "ada", email: "ada@example.com", name: "Ada", surname: "Lovelace"));
        var service = new UserLookupAppService(provider);

        var dto = await service.GetAsync(id);

        dto.Id.ShouldBe(id);
        dto.UserName.ShouldBe("ada");
        dto.Email.ShouldBe("ada@example.com");
        dto.DisplayName.ShouldBe("Ada Lovelace");
    }

    [Fact]
    public async Task GetAsync_rejects_a_missing_user()
    {
        var id = Guid.NewGuid();
        var provider = Substitute.For<IExternalUserLookupServiceProvider>();
        provider.FindByIdAsync(id, Arg.Any<CancellationToken>()).Returns((IUserData?)null);
        var service = new UserLookupAppService(provider);

        await Should.ThrowAsync<EntityNotFoundException>(() => service.GetAsync(id));
    }

    [Fact]
    public async Task SearchAsync_returns_the_provider_page()
    {
        var id = Guid.NewGuid();
        var provider = Substitute.For<IExternalUserLookupServiceProvider>();
        provider.GetCountAsync("ad", Arg.Any<CancellationToken>()).Returns(1);
        provider.SearchAsync(null, "ad", 10, 0, Arg.Any<CancellationToken>())
            .Returns(new List<IUserData> { new UserData(id, "ada", name: "Ada") });
        var service = new UserLookupAppService(provider);

        var result = await service.SearchAsync(new UserLookupSearchInput
        {
            Filter = "ad",
            MaxResultCount = 10,
            SkipCount = 0
        });

        result.TotalCount.ShouldBe(1);
        result.Items.Count.ShouldBe(1);
        result.Items[0].UserName.ShouldBe("ada");
    }
}
