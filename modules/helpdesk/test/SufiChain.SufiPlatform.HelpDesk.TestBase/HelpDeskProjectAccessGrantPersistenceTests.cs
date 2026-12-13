using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public abstract class HelpDeskProjectAccessGrantPersistenceTests<TModule> : HelpDeskProjectAccessGrantTestBase<TModule>
    where TModule : IAbpModule
{
    public static TheoryData<HelpDeskProjectAccessPrincipalKind> PrincipalKinds { get; } = new()
    {
        HelpDeskProjectAccessPrincipalKind.User,
        HelpDeskProjectAccessPrincipalKind.Role,
        HelpDeskProjectAccessPrincipalKind.OrganizationUnit
    };

    [Theory]
    [MemberData(nameof(PrincipalKinds))]
    public async Task Regrant_after_revoke_restores_the_same_row(HelpDeskProjectAccessPrincipalKind kind)
    {
        using var tenant = GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid());
        await AssertRegrantCycleAsync(kind);
    }

    [Fact]
    public async Task Regrant_on_the_host_restores_the_same_row()
    {
        GetRequiredService<ICurrentTenant>().Id.ShouldBeNull();
        await AssertRegrantCycleAsync(HelpDeskProjectAccessPrincipalKind.User);
    }

    private async Task AssertRegrantCycleAsync(HelpDeskProjectAccessPrincipalKind kind)
    {
        var project = await SeedProjectAsync();
        var principalId = Guid.NewGuid();

        var first = await GrantAsync(project.Id, kind, principalId);
        var created = await RequiredGrantAsync(project.Id, kind, principalId);
        (await ActorCanOpenAsync(project.Id, kind, principalId)).ShouldBeTrue();

        await RevokeAsync(project.Id, first.Id);
        (await ActorCanOpenAsync(project.Id, kind, principalId)).ShouldBeFalse();
        (await RequiredGrantAsync(project.Id, kind, principalId)).IsDeleted.ShouldBeTrue();

        var second = await GrantAsync(project.Id, kind, principalId);
        second.Id.ShouldBe(first.Id);
        (await ActorCanOpenAsync(project.Id, kind, principalId)).ShouldBeTrue();

        await RevokeAsync(project.Id, second.Id);
        (await ActorCanOpenAsync(project.Id, kind, principalId)).ShouldBeFalse();
        var third = await GrantAsync(project.Id, kind, principalId);

        third.Id.ShouldBe(first.Id);
        (await CountIncludingDeletedAsync(project.Id)).ShouldBe(1);
        var restored = await RequiredGrantAsync(project.Id, kind, principalId);
        restored.IsDeleted.ShouldBeFalse();
        restored.DeletionTime.ShouldBeNull();
        restored.DeleterId.ShouldBeNull();
        restored.CreationTime.ShouldBe(created.CreationTime);
        restored.CreatorId.ShouldBe(created.CreatorId);
        created.CreationTime.ShouldNotBe(default);
        (await ActorCanOpenAsync(project.Id, kind, principalId)).ShouldBeTrue();
    }

    [Fact]
    public async Task An_active_grant_returns_the_coded_duplicate_error()
    {
        var project = await SeedProjectAsync();
        var principalId = Guid.NewGuid();
        await GrantAsync(project.Id, HelpDeskProjectAccessPrincipalKind.User, principalId);

        var error = await Should.ThrowAsync<BusinessException>(() =>
            GrantAsync(project.Id, HelpDeskProjectAccessPrincipalKind.User, principalId));

        error.Code.ShouldBe(HelpDeskErrorCodes.DuplicateProjectAccessGrant);
        error.InnerException.ShouldBeNull();
        HelpDeskProjectAccessGrantConflicts.IsUniqueViolation(error).ShouldBeFalse();
        (await CountIncludingDeletedAsync(project.Id)).ShouldBe(1);
    }

    [Fact]
    public async Task A_soft_deleted_grant_in_one_tenant_does_not_block_another_tenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var principalId = Guid.NewGuid();
        const HelpDeskProjectAccessPrincipalKind kind = HelpDeskProjectAccessPrincipalKind.Role;

        using (GetRequiredService<ICurrentTenant>().Change(tenantA))
        {
            await InUnit(async () =>
            {
                var grant = new HelpDeskProjectAccessGrant(Guid.NewGuid(), projectId, kind, principalId, tenantA);
                await Grants.InsertAsync(grant, autoSave: true);
                await Grants.DeleteAsync(grant, autoSave: true);
            });
        }

        using (GetRequiredService<ICurrentTenant>().Change(tenantB))
        {
            await InUnit(async () =>
            {
                var grant = new HelpDeskProjectAccessGrant(Guid.NewGuid(), projectId, kind, principalId, tenantB);
                await Grants.InsertAsync(grant, autoSave: true);
                var active = await Grants.FindAsync(projectId, kind, principalId);
                active.ShouldNotBeNull();
                active!.IsDeleted.ShouldBeFalse();
            });

            var project = await SeedProjectAsync();
            var granted = await GrantAsync(project.Id, kind, principalId);
            granted.Id.ShouldNotBe(Guid.Empty);
            (await ActorCanOpenAsync(project.Id, kind, principalId)).ShouldBeTrue();
        }

        using (GetRequiredService<ICurrentTenant>().Change(tenantA))
        {
            await InUnit(async () =>
                (await Grants.FindAsync(projectId, kind, principalId)).ShouldBeNull());
            var revoked = await RequiredGrantAsync(projectId, kind, principalId);
            revoked.IsDeleted.ShouldBeTrue();
            (await ActorCanOpenAsync(projectId, kind, principalId)).ShouldBeFalse();
        }

        await InUnit(async () =>
        {
            using (GetRequiredService<IDataFilter>().Disable<IMultiTenant>())
            using (GetRequiredService<IDataFilter>().Disable<ISoftDelete>())
            {
                var rows = await Grants.GetListByProjectAsync(projectId);
                rows.Count.ShouldBe(2);
                rows.Count(row => row.IsDeleted).ShouldBe(1);
                rows.Select(row => row.TenantId).OrderBy(id => id).ShouldBe(new Guid?[] { tenantA, tenantB }.OrderBy(id => id));
            }
        });
    }
}

public abstract class HelpDeskProjectAccessGrantRaceTests<TModule> : HelpDeskProjectAccessGrantTestBase<TModule>
    where TModule : IAbpModule
{
    [Fact]
    public async Task A_unique_violation_on_insert_is_the_coded_duplicate_error()
    {
        using var tenant = GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid());
        var project = await SeedProjectAsync();
        var principalId = Guid.NewGuid();
        await GrantAsync(project.Id, HelpDeskProjectAccessPrincipalKind.OrganizationUnit, principalId);

        var error = await Should.ThrowAsync<BusinessException>(() =>
            GrantAsync(project.Id, HelpDeskProjectAccessPrincipalKind.OrganizationUnit, principalId));

        error.Code.ShouldBe(HelpDeskErrorCodes.DuplicateProjectAccessGrant);
        HelpDeskProjectAccessGrantConflicts.IsUniqueViolation(error).ShouldBeTrue();
        (await CountIncludingDeletedAsync(project.Id)).ShouldBe(1);
    }
}
