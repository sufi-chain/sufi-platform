using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(HelpDeskDomainModule))]
public class HelpDeskProjectAccessGrantTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);

        context.Services.Replace(ServiceDescriptor.Singleton<IIdentityUserRepository>(Users()));
        context.Services.Replace(ServiceDescriptor.Singleton<IIdentityRoleRepository>(Roles()));
        context.Services.Replace(ServiceDescriptor.Singleton<IOrganizationUnitRepository>(OrganizationUnits()));
        context.Services.Replace(ServiceDescriptor.Transient<IHelpDeskProjectAccessAppService>(provider =>
        {
            var service = ActivatorUtilities.CreateInstance<HelpDeskProjectAccessAppService>(provider);
            service.LazyServiceProvider = provider.GetRequiredService<IAbpLazyServiceProvider>();
            return service;
        }));
    }

    private static IIdentityUserRepository Users()
    {
        var repository = Substitute.For<IIdentityUserRepository>();
        repository
            .FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => new IdentityUser(call.ArgAt<Guid>(0), "agent", "agent@example.com"));
        return repository;
    }

    private static IIdentityRoleRepository Roles()
    {
        var repository = Substitute.For<IIdentityRoleRepository>();
        repository
            .FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => new IdentityRole(call.ArgAt<Guid>(0), "agent"));
        return repository;
    }

    private static IOrganizationUnitRepository OrganizationUnits()
    {
        var repository = Substitute.For<IOrganizationUnitRepository>();
        repository
            .FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => new OrganizationUnit(call.ArgAt<Guid>(0), "QA"));
        return repository;
    }
}

public abstract class HelpDeskProjectAccessGrantTestBase<TModule> : AbpIntegratedTest<TModule>
    where TModule : IAbpModule
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    protected IHelpDeskProjectAccessAppService Service
    {
        get
        {
            var service = GetRequiredService<IHelpDeskProjectAccessAppService>();
            if (service is ApplicationService applicationService)
            {
                applicationService.LazyServiceProvider ??= GetRequiredService<IAbpLazyServiceProvider>();
            }

            return service;
        }
    }

    protected IHelpDeskProjectAccessGrantRepository Grants => GetRequiredService<IHelpDeskProjectAccessGrantRepository>();

    protected async Task<HelpDeskProject> SeedProjectAsync()
    {
        var tenantId = GetRequiredService<ICurrentTenant>().Id;
        var suffix = Guid.NewGuid().ToString("N")[..12];
        var project = new HelpDeskProject(Guid.NewGuid(), "Desk " + suffix, "desk-" + suffix, tenantId);
        await InUnit(async () =>
            await GetRequiredService<IHelpDeskProjectRepository>().InsertAsync(project, autoSave: true));
        return project;
    }

    protected async Task<HelpDeskProjectAccessGrantDto> GrantAsync(
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind kind,
        Guid principalId)
    {
        HelpDeskProjectAccessGrantDto granted = null!;
        await InUnit(async () =>
        {
            granted = await Service.GrantAsync(projectId, new GrantHelpDeskProjectAccessInput
            {
                PrincipalKind = kind,
                PrincipalId = principalId
            });
        });
        return granted;
    }

    protected Task RevokeAsync(Guid projectId, Guid grantId) =>
        InUnit(() => Service.RevokeAsync(projectId, grantId));

    protected async Task<HelpDeskProjectAccessGrant> RequiredGrantAsync(
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind kind,
        Guid principalId)
    {
        HelpDeskProjectAccessGrant grant = null!;
        await InUnit(async () =>
        {
            grant = await Grants.FindIncludingDeletedAsync(projectId, kind, principalId)
                ?? throw new InvalidOperationException("Grant was not stored.");
        });
        return grant;
    }

    protected async Task<int> CountIncludingDeletedAsync(Guid projectId)
    {
        var count = 0;
        await InUnit(async () =>
        {
            using (GetRequiredService<IDataFilter>().Disable<ISoftDelete>())
            {
                count = (await Grants.GetListByProjectAsync(projectId)).Count;
            }
        });
        return count;
    }

    protected async Task<bool> ActorCanOpenAsync(
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind kind,
        Guid principalId)
    {
        var allowed = false;
        await InUnit(async () =>
        {
            var checker = new HelpDeskProjectAccessChecker(new FixedActorResolver(Actor(kind, principalId)), Grants);
            allowed = (await checker.GetScopeAsync()).Allows(projectId);
        });
        return allowed;
    }

    protected async Task InUnit(Func<Task> action)
    {
        using var unitOfWork = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        await action();
        await unitOfWork.CompleteAsync();
    }

    protected static HelpDeskProjectAccessActor Actor(HelpDeskProjectAccessPrincipalKind kind, Guid principalId) => new()
    {
        IsAuthenticated = true,
        UserId = kind == HelpDeskProjectAccessPrincipalKind.User ? principalId : Guid.NewGuid(),
        RoleIds = kind == HelpDeskProjectAccessPrincipalKind.Role ? [principalId] : [],
        OrganizationUnitIds = kind == HelpDeskProjectAccessPrincipalKind.OrganizationUnit ? [principalId] : []
    };

    private sealed class FixedActorResolver : IHelpDeskProjectAccessActorResolver
    {
        private readonly HelpDeskProjectAccessActor _actor;

        public FixedActorResolver(HelpDeskProjectAccessActor actor) => _actor = actor;

        public Task<HelpDeskProjectAccessActor> ResolveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_actor);
    }
}

public static class HelpDeskProjectAccessGrantLookupHiding
{
    public static void Register<TRepository>(IServiceCollection services)
        where TRepository : class, IHelpDeskProjectAccessGrantRepository
    {
        services.AddTransient<TRepository>();
        services.Replace(ServiceDescriptor.Transient<IHelpDeskProjectAccessGrantRepository>(provider =>
        {
            var inner = provider.GetRequiredService<TRepository>();
            var proxy = DispatchProxy.Create<IHelpDeskProjectAccessGrantRepository, HideGrantLookupProxy>();
            ((HideGrantLookupProxy)(object)proxy).Target = inner;
            return proxy;
        }));
    }
}

public class HideGrantLookupProxy : DispatchProxy
{
    public IHelpDeskProjectAccessGrantRepository? Target { get; set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod == null || Target == null)
        {
            throw new InvalidOperationException("Grant lookup proxy is not bound.");
        }

        if (targetMethod.Name == nameof(IHelpDeskProjectAccessGrantRepository.FindIncludingDeletedAsync))
        {
            return Task.FromResult<HelpDeskProjectAccessGrant?>(null);
        }

        try
        {
            return targetMethod.Invoke(Target, args);
        }
        catch (TargetInvocationException exception)
        {
            throw exception.InnerException ?? exception;
        }
    }
}

public class HelpDeskProjectAccessGrantConflictTests
{
    [Fact]
    public void Sql_Server_unique_index_numbers_are_duplicate_grants()
    {
        HelpDeskProjectAccessGrantConflicts.IsUniqueViolation(new NumberedException(2601)).ShouldBeTrue();
        HelpDeskProjectAccessGrantConflicts.IsUniqueViolation(new NumberedException(2627)).ShouldBeTrue();
    }

    [Fact]
    public void Sqlite_and_Mongo_duplicate_messages_are_duplicate_grants()
    {
        HelpDeskProjectAccessGrantConflicts.IsUniqueViolation(
            new InvalidOperationException("SQLite Error 19: 'UNIQUE constraint failed: SufiHelpDesk.ProjectAccessGrants'"))
            .ShouldBeTrue();
        HelpDeskProjectAccessGrantConflicts.IsUniqueViolation(
            new InvalidOperationException("E11000 duplicate key error collection: ProjectAccessGrants"))
            .ShouldBeTrue();
        HelpDeskProjectAccessGrantConflicts.IsUniqueViolation(new InvalidOperationException("timeout")).ShouldBeFalse();
    }

    private sealed class NumberedException : Exception
    {
        public NumberedException(int number) => Number = number;

        public int Number { get; }
    }
}
