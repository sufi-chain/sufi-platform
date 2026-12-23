using NSubstitute;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.Users;

public class UserLookupServiceTests
{
    [Fact]
    public void ToAbpUserData_copies_identity_fields_and_extra_properties()
    {
        var extra = new ExtraPropertyDictionary { ["Dept"] = "Ops" };
        var user = new TestUser(Guid.NewGuid(), "ada")
        {
            Email = "ada@example.com",
            Name = "Ada",
            Surname = "Lovelace",
            ExtraProperties = extra
        };

        var data = user.ToAbpUserData();

        data.Id.ShouldBe(user.Id);
        data.UserName.ShouldBe("ada");
        data.Email.ShouldBe("ada@example.com");
        data.Name.ShouldBe("Ada");
        data.Surname.ShouldBe("Lovelace");
        data.ExtraProperties["Dept"].ShouldBe("Ops");
    }

    [Fact]
    public void DisplayName_falls_back_to_user_name_when_name_is_blank()
    {
        new UserLookupDto { UserName = "ada" }.DisplayName.ShouldBe("ada");
        new UserLookupDto { UserName = "ada", Name = "Ada", Surname = "Lovelace" }.DisplayName.ShouldBe("Ada Lovelace");
    }

    [Fact]
    public async Task FindById_returns_the_local_user_when_no_external_provider_is_set()
    {
        var user = new TestUser(Guid.NewGuid(), "ada");
        var repository = Substitute.For<IUserRepository<TestUser>>();
        repository.FindAsync(user.Id, cancellationToken: Arg.Any<CancellationToken>()).Returns(user);
        var service = CreateService(repository);

        (await service.FindByIdAsync(user.Id)).ShouldBe(user);
    }

    [Fact]
    public async Task FindById_skips_the_external_lookup_when_the_local_user_exists()
    {
        var user = new TestUser(Guid.NewGuid(), "ada");
        var repository = Substitute.For<IUserRepository<TestUser>>();
        repository.FindAsync(user.Id, cancellationToken: Arg.Any<CancellationToken>()).Returns(user);
        var external = Substitute.For<IExternalUserLookupServiceProvider>();
        var service = CreateService(repository);
        service.ExternalUserLookupServiceProvider = external;

        (await service.FindByIdAsync(user.Id)).ShouldBe(user);
        await external.DidNotReceive().FindByIdAsync(user.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FindById_inserts_a_local_mirror_when_the_external_user_exists()
    {
        var id = Guid.NewGuid();
        var mirrored = new TestUser(id, "ada");
        var repository = Substitute.For<IUserRepository<TestUser>>();
        repository.FindAsync(id, cancellationToken: Arg.Any<CancellationToken>())
            .Returns((TestUser?)null, mirrored);
        var external = Substitute.For<IExternalUserLookupServiceProvider>();
        external.FindByIdAsync(id, Arg.Any<CancellationToken>())
            .Returns(new UserData(id, "ada"));
        var uow = CreateUnitOfWorkManager();
        var service = CreateService(repository, uow);
        service.ExternalUserLookupServiceProvider = external;
        service.SkipLocalHit = false;

        (await service.FindByIdAsync(id)).ShouldBe(mirrored);
        await repository.Received(1).InsertAsync(Arg.Is<TestUser>(user => user.Id == id), cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FindById_deletes_the_local_mirror_when_the_external_user_is_missing()
    {
        var user = new TestUser(Guid.NewGuid(), "ada");
        var repository = Substitute.For<IUserRepository<TestUser>>();
        repository.FindAsync(user.Id, cancellationToken: Arg.Any<CancellationToken>()).Returns(user);
        var external = Substitute.For<IExternalUserLookupServiceProvider>();
        external.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns((IUserData?)null);
        var service = CreateService(repository, CreateUnitOfWorkManager());
        service.ExternalUserLookupServiceProvider = external;
        service.SkipLocalHit = false;

        (await service.FindByIdAsync(user.Id)).ShouldBeNull();
        await repository.Received(1).DeleteAsync(user, cancellationToken: Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Search_uses_the_local_repository_when_no_external_provider_is_set()
    {
        var user = new TestUser(Guid.NewGuid(), "ada");
        var repository = Substitute.For<IUserRepository<TestUser>>();
        repository.SearchAsync(null, 10, 0, "ad", Arg.Any<CancellationToken>())
            .Returns(new List<TestUser> { user });
        var service = CreateService(repository);

        var result = await service.SearchAsync(filter: "ad", maxResultCount: 10);

        result.Count.ShouldBe(1);
        result[0].UserName.ShouldBe("ada");
    }

    private static TestUserLookupService CreateService(
        IUserRepository<TestUser> repository,
        IUnitOfWorkManager? unitOfWorkManager = null)
    {
        return new TestUserLookupService(repository, unitOfWorkManager ?? Substitute.For<IUnitOfWorkManager>());
    }

    private static IUnitOfWorkManager CreateUnitOfWorkManager()
    {
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var manager = Substitute.For<IUnitOfWorkManager>();
        manager.Begin(requiresNew: true).Returns(unitOfWork);
        return manager;
    }

    private sealed class TestUserLookupService : UserLookupService<TestUser, IUserRepository<TestUser>>
    {
        public TestUserLookupService(
            IUserRepository<TestUser> userRepository,
            IUnitOfWorkManager unitOfWorkManager)
            : base(userRepository, unitOfWorkManager)
        {
        }

        public bool SkipLocalHit
        {
            set => SkipExternalLookupIfLocalUserExists = value;
        }

        protected override TestUser CreateUser(IUserData externalUser)
        {
            return new TestUser(externalUser.Id, externalUser.UserName)
            {
                Email = externalUser.Email,
                Name = externalUser.Name,
                Surname = externalUser.Surname
            };
        }
    }

    public sealed class TestUser : IUser
    {
        public TestUser(Guid id, string userName)
        {
            Id = id;
            UserName = userName;
        }

        public Guid Id { get; }

        public Guid? TenantId { get; set; }

        public string UserName { get; }

        public string? Email { get; set; }

        public string? Name { get; set; }

        public string? Surname { get; set; }

        public bool IsActive { get; set; } = true;

        public bool EmailConfirmed { get; set; }

        public string? PhoneNumber { get; set; }

        public bool PhoneNumberConfirmed { get; set; }

        public ExtraPropertyDictionary ExtraProperties { get; set; } = new();

        public object?[] GetKeys() => new object?[] { Id };

        public string GetObjectKey() => Id.ToString();
    }
}
