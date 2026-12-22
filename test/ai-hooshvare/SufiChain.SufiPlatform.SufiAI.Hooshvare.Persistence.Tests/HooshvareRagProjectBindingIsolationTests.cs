using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public abstract class HooshvareRagProjectBindingIsolationTests<TModule> : AbpIntegratedTest<TModule>
    where TModule : IAbpModule
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    [Fact]
    public async Task Soft_deleted_rag_binding_can_be_recreated()
    {
        var tenantId = Guid.NewGuid();
        var hooshvareId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var first = new HooshvareRagProjectBinding(
            Guid.NewGuid(),
            tenantId,
            hooshvareId,
            projectId,
            HooshvareRagSourceNames.HelpDeskKnowledgeBase);

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            await InUnitAsync(repository => repository.InsertAsync(first, autoSave: true));
            await InUnitAsync(repository => repository.DeleteAsync(first, autoSave: true));
            var second = new HooshvareRagProjectBinding(
                Guid.NewGuid(),
                tenantId,
                hooshvareId,
                projectId,
                HooshvareRagSourceNames.HelpDeskKnowledgeBase);
            await InUnitAsync(repository => repository.InsertAsync(second, autoSave: true));
            await InUnitAsync(async repository =>
            {
                var loaded = await repository.FindAsync(
                    hooshvareId,
                    projectId,
                    HooshvareRagSourceNames.HelpDeskKnowledgeBase);
                loaded.ShouldNotBeNull();
                loaded!.Id.ShouldBe(second.Id);
            });
        }
    }

    [Fact]
    public async Task Soft_deleted_chat_agent_key_can_be_recreated()
    {
        var tenantId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var first = new SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents.ChatAgentProfile(
            Guid.NewGuid(),
            tenantId,
            ownerId,
            "Desk",
            "desk",
            "Help");

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false))
            {
                var profiles = GetRequiredService<Volo.Abp.Domain.Repositories.IRepository<SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents.ChatAgentProfile, Guid>>();
                await profiles.InsertAsync(first, autoSave: true);
                await profiles.DeleteAsync(first, autoSave: true);
                var second = new SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents.ChatAgentProfile(
                    Guid.NewGuid(),
                    tenantId,
                    ownerId,
                    "Desk",
                    "desk",
                    "Help");
                await profiles.InsertAsync(second, autoSave: true);
                (await profiles.FindAsync(second.Id)).ShouldNotBeNull();
                await uow.CompleteAsync();
            }
        }
    }

    [Fact]
    public async Task FindByKey_prefers_the_live_definition_after_soft_delete()
    {
        var tenantId = Guid.NewGuid();
        var key = "custom.reuse-key";
        var first = new HooshvareDefinition(
            Guid.NewGuid(),
            tenantId,
            sourceModule: "Custom",
            displayName: "First",
            kind: HooshvareKind.Assistant,
            purpose: "Reuse",
            workspaceId: Guid.Empty,
            systemPrompt: "first",
            persistChatSession: false,
            key: key);

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false))
            {
                var definitions = GetRequiredService<IHooshvareDefinitionRepository>();
                await definitions.InsertAsync(first, autoSave: true);
                await definitions.DeleteAsync(first, autoSave: true);
                var second = new HooshvareDefinition(
                    Guid.NewGuid(),
                    tenantId,
                    sourceModule: "Custom",
                    displayName: "Second",
                    kind: HooshvareKind.Assistant,
                    purpose: "Reuse",
                    workspaceId: Guid.Empty,
                    systemPrompt: "second",
                    persistChatSession: false,
                    key: key);
                await definitions.InsertAsync(second, autoSave: true);
                var loaded = await definitions.FindByKeyAsync(key, tenantId);
                loaded.ShouldNotBeNull();
                loaded!.Id.ShouldBe(second.Id);
                loaded.IsDeleted.ShouldBeFalse();
                await uow.CompleteAsync();
            }
        }
    }

    [Fact]
    public async Task Should_Hide_A_Binding_From_Another_Tenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var binding = new HooshvareRagProjectBinding(
            Guid.NewGuid(),
            tenantA,
            Guid.NewGuid(),
            Guid.NewGuid(),
            HooshvareRagSourceNames.HelpDeskKnowledgeBase);

        using (GetRequiredService<ICurrentTenant>().Change(tenantA))
        {
            await InUnitAsync(repository => repository.InsertAsync(binding, autoSave: true));
            await InUnitAsync(async repository =>
            {
                var loaded = await repository.GetAsync(binding.Id);
                loaded.IsEnabled.ShouldBeTrue();
                loaded.SourceName.ShouldBe(HooshvareRagSourceNames.HelpDeskKnowledgeBase);
            });
        }

        using (GetRequiredService<ICurrentTenant>().Change(tenantB))
        {
            await InUnitAsync(async repository =>
                (await repository.FindAsync(binding.Id)).ShouldBeNull());
        }

        using (GetRequiredService<IDataFilter>().Disable<IMultiTenant>())
        {
            await InUnitAsync(async repository =>
                (await repository.FindAsync(binding.Id)).ShouldNotBeNull());
        }
    }

    private async Task InUnitAsync(Func<IHooshvareRagProjectBindingRepository, Task> action)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        await action(GetRequiredService<IHooshvareRagProjectBindingRepository>());
        await uow.CompleteAsync();
    }
}
