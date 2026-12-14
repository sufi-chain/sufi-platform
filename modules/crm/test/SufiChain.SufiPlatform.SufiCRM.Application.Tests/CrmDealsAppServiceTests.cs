using Microsoft.AspNetCore.Components;
using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Features;
using SufiChain.SufiPlatform.SufiCRM.Pages;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM;

[Collection("CrmDeals")]
public class CrmDealsAppServiceTests : CrmDealsTestBase<CrmDealsTestModule>
{
    public CrmDealsAppServiceTests()
    {
        CrmDealsTestFeatureValueProvider.DealsEnabled = true;
    }

    [Fact]
    public async Task Deals_feature_defaults_to_off()
    {
        var definition = await GetRequiredService<IFeatureDefinitionManager>().GetAsync(SufiCrmDealFeatures.Enable);
        definition.DefaultValue.ShouldBe("false");
    }

    [Fact]
    public async Task Feature_off_refuses_company_create()
    {
        CrmDealsTestFeatureValueProvider.DealsEnabled = false;
        var error = await Should.ThrowAsync<AbpAuthorizationException>(() =>
            GetRequiredService<ICompanyAppService>().CreateAsync(new CreateUpdateCompanyDto { Name = "Blocked" }));
        error.ShouldNotBeNull();
    }

    [Fact]
    public async Task Empty_pipeline_name_is_rejected()
    {
        using (GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
        {
            var pipelines = GetRequiredService<IPipelineAppService>();
            var error = await Should.ThrowAsync<BusinessException>(() =>
                pipelines.CreateAsync(new CreateUpdatePipelineDto
                {
                    Name = "   ",
                    Stages = new List<StageInput> { new() { Name = "New" } }
                }));
            error.Code.ShouldBe(CrmErrorCodes.PipelineNameRequired);
        }
    }

    [Fact]
    public async Task Crud_permissions_events_and_tenant_isolation()
    {
        var companies = GetRequiredService<ICompanyAppService>();
        var links = GetRequiredService<IContactCompanyLinkAppService>();
        var pipelines = GetRequiredService<IPipelineAppService>();
        var deals = GetRequiredService<IDealAppService>();
        var activities = GetRequiredService<IActivityAppService>();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        Guid companyId;
        Guid dealId;

        using (GetRequiredService<ICurrentTenant>().Change(tenantA))
        {
            var company = await companies.CreateAsync(new CreateUpdateCompanyDto { Name = "Acme", Email = "acme@example.com" });
            companyId = company.Id;
            company.Name.ShouldBe("Acme");

            var updated = await companies.UpdateAsync(companyId, new CreateUpdateCompanyDto { Name = "Acme Ltd", Email = "acme@example.com" });
            updated.Name.ShouldBe("Acme Ltd");

            var link = await links.LinkAsync(new LinkContactToCompanyInput
            {
                CompanyId = companyId,
                ContactId = contactId,
                JobTitle = "Buyer"
            });
            link.JobTitle.ShouldBe("Buyer");
            (await links.GetListByCompanyAsync(companyId)).Items.Count.ShouldBe(1);
            (await links.GetListByContactAsync(contactId)).Items.Single().CompanyId.ShouldBe(companyId);

            var pipeline = await pipelines.CreateAsync(new CreateUpdatePipelineDto
            {
                Name = "Sales",
                IsDefault = true,
                Stages = new List<StageInput>
                {
                    new() { Name = "New" },
                    new() { Name = "Won stage" }
                }
            });
            pipeline.Stages.Count.ShouldBe(2);

            var deal = await deals.CreateAsync(new CreateUpdateDealDto
            {
                Title = "First deal",
                CompanyId = companyId,
                ContactId = contactId,
                PipelineId = pipeline.Id,
                StageId = pipeline.Stages[0].Id,
                Amount = 10m,
                Currency = "IRR"
            });
            dealId = deal.Id;
            deal.CompanyName.ShouldBe("Acme Ltd");
            deal.StageName.ShouldBe("New");

            var moved = await deals.MoveToStageAsync(dealId, new MoveDealStageInput { StageId = pipeline.Stages[1].Id });
            moved.StageId.ShouldBe(pipeline.Stages[1].Id);
            var board = await deals.GetBoardAsync(pipeline.Id);
            board.Columns.Single(x => x.StageId == pipeline.Stages[1].Id).Deals.Single().Id.ShouldBe(dealId);

            var activity = await activities.CreateAsync(new CreateUpdateActivityDto
            {
                Subject = "Called",
                Type = ActivityType.Call,
                DealId = dealId,
                CompanyId = companyId
            });
            (await activities.GetListAsync(new GetActivitiesInput { DealId = dealId, MaxResultCount = 20 })).Items.Single().Id.ShouldBe(activity.Id);

            await activities.DeleteAsync(activity.Id);
            (await activities.GetListAsync(new GetActivitiesInput { DealId = dealId, MaxResultCount = 20 })).Items.ShouldBeEmpty();
            await deals.DeleteAsync(dealId);
            (await deals.GetListAsync(new GetDealsInput { MaxResultCount = 20 })).Items.ShouldBeEmpty();
        }

        var collector = GetRequiredService<CrmDealEventCollector>();
        collector.Created.ShouldContain(x => x.DealId == dealId && x.TenantId == tenantA);
        collector.StageChanged.ShouldContain(x => x.DealId == dealId && x.TenantId == tenantA && x.FromStageId != x.ToStageId);

        using (GetRequiredService<ICurrentTenant>().Change(tenantB))
        {
            (await companies.GetListAsync(new GetCompaniesInput { MaxResultCount = 20 })).TotalCount.ShouldBe(0);
            await Should.ThrowAsync<EntityNotFoundException>(() => companies.GetAsync(companyId));
            (await links.GetListByContactAsync(contactId)).Items.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task Second_tenant_cannot_read_or_edit_companies_deals_or_activities()
    {
        var companies = GetRequiredService<ICompanyAppService>();
        var pipelines = GetRequiredService<IPipelineAppService>();
        var deals = GetRequiredService<IDealAppService>();
        var activities = GetRequiredService<IActivityAppService>();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        Guid companyId;
        Guid dealId;
        Guid activityId;
        Guid pipelineId;
        Guid stageId;

        using (GetRequiredService<ICurrentTenant>().Change(tenantA))
        {
            companyId = (await companies.CreateAsync(new CreateUpdateCompanyDto { Name = "Northwind" })).Id;
            var pipeline = await pipelines.CreateAsync(new CreateUpdatePipelineDto
            {
                Name = "North",
                IsDefault = true,
                Stages = new List<StageInput> { new() { Name = "Lead" }, new() { Name = "Won" } }
            });
            pipelineId = pipeline.Id;
            stageId = pipeline.Stages[0].Id;
            dealId = (await deals.CreateAsync(new CreateUpdateDealDto
            {
                Title = "North deal",
                CompanyId = companyId,
                PipelineId = pipelineId,
                StageId = stageId
            })).Id;
            activityId = (await activities.CreateAsync(new CreateUpdateActivityDto
            {
                Subject = "North note",
                Type = ActivityType.Note,
                DealId = dealId,
                CompanyId = companyId
            })).Id;
        }

        using (GetRequiredService<ICurrentTenant>().Change(tenantB))
        {
            (await companies.GetListAsync(new GetCompaniesInput { MaxResultCount = 20 })).TotalCount.ShouldBe(0);
            (await deals.GetListAsync(new GetDealsInput { MaxResultCount = 20 })).TotalCount.ShouldBe(0);
            (await activities.GetListAsync(new GetActivitiesInput { MaxResultCount = 20 })).TotalCount.ShouldBe(0);
            await Should.ThrowAsync<EntityNotFoundException>(() => companies.GetAsync(companyId));
            await Should.ThrowAsync<EntityNotFoundException>(() => deals.GetAsync(dealId));
            await Should.ThrowAsync<EntityNotFoundException>(() => activities.GetAsync(activityId));
            await Should.ThrowAsync<EntityNotFoundException>(() => companies.UpdateAsync(companyId, new CreateUpdateCompanyDto { Name = "Taken" }));
            await Should.ThrowAsync<EntityNotFoundException>(() => deals.UpdateAsync(dealId, new CreateUpdateDealDto
            {
                Title = "Taken",
                PipelineId = pipelineId,
                StageId = stageId
            }));
            await Should.ThrowAsync<EntityNotFoundException>(() => activities.UpdateAsync(activityId, new CreateUpdateActivityDto
            {
                Subject = "Taken",
                Type = ActivityType.Note,
                DealId = dealId,
                CompanyId = companyId
            }));
        }

        using (GetRequiredService<ICurrentTenant>().Change(tenantA))
        {
            (await companies.GetAsync(companyId)).Name.ShouldBe("Northwind");
            (await deals.GetAsync(dealId)).Title.ShouldBe("North deal");
            (await activities.GetAsync(activityId)).Subject.ShouldBe("North note");
        }
    }

    [Fact]
    public async Task Create_with_or_without_company_returns_it_on_get_and_board()
    {
        var companies = GetRequiredService<ICompanyAppService>();
        var pipelines = GetRequiredService<IPipelineAppService>();
        var deals = GetRequiredService<IDealAppService>();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        using (GetRequiredService<ICurrentTenant>().Change(tenantA))
        {
            var acme = await companies.CreateAsync(new CreateUpdateCompanyDto { Name = "Acme Ltd" });
            var northwind = await companies.CreateAsync(new CreateUpdateCompanyDto { Name = "Northwind" });
            var pipeline = await pipelines.CreateAsync(new CreateUpdatePipelineDto
            {
                Name = "Sales",
                IsDefault = true,
                Stages = new List<StageInput> { new() { Name = "New" } }
            });
            var stageId = pipeline.Stages[0].Id;

            var withCompany = await deals.CreateAsync(new CreateUpdateDealDto
            {
                Title = "With company",
                CompanyId = acme.Id,
                PipelineId = pipeline.Id,
                StageId = stageId
            });
            withCompany.CompanyId.ShouldBe(acme.Id);
            withCompany.CompanyName.ShouldBe("Acme Ltd");
            (await deals.GetAsync(withCompany.Id)).CompanyId.ShouldBe(acme.Id);
            (await deals.GetBoardAsync(pipeline.Id)).Columns.Single().Deals.Single(x => x.Id == withCompany.Id).CompanyId.ShouldBe(acme.Id);

            var withoutCompany = await deals.CreateAsync(new CreateUpdateDealDto
            {
                Title = "Without company",
                PipelineId = pipeline.Id,
                StageId = stageId
            });
            withoutCompany.CompanyId.ShouldBeNull();
            withoutCompany.CompanyName.ShouldBeNull();
            (await deals.GetAsync(withoutCompany.Id)).CompanyId.ShouldBeNull();
            (await deals.GetBoardAsync(pipeline.Id)).Columns.Single().Deals.Single(x => x.Id == withoutCompany.Id).CompanyId.ShouldBeNull();

            var changed = await deals.UpdateAsync(withCompany.Id, new CreateUpdateDealDto
            {
                Title = withCompany.Title,
                CompanyId = northwind.Id,
                PipelineId = pipeline.Id,
                StageId = stageId
            });
            changed.CompanyId.ShouldBe(northwind.Id);
            changed.CompanyName.ShouldBe("Northwind");

            var cleared = await deals.UpdateAsync(withCompany.Id, new CreateUpdateDealDto
            {
                Title = withCompany.Title,
                CompanyId = null,
                PipelineId = pipeline.Id,
                StageId = stageId
            });
            cleared.CompanyId.ShouldBeNull();
            cleared.CompanyName.ShouldBeNull();
            (await deals.GetAsync(withCompany.Id)).CompanyId.ShouldBeNull();

            var keyword = await companies.GetListAsync(new GetCompaniesInput { Keyword = "Acme", MaxResultCount = 20 });
            keyword.Items.Single().Id.ShouldBe(acme.Id);
        }

        using (GetRequiredService<ICurrentTenant>().Change(tenantB))
        {
            var other = await companies.CreateAsync(new CreateUpdateCompanyDto { Name = "Other Co" });
            var listed = await companies.GetListAsync(new GetCompaniesInput { Keyword = "Acme", MaxResultCount = 20 });
            listed.TotalCount.ShouldBe(0);
            var own = await companies.GetListAsync(new GetCompaniesInput { MaxResultCount = 20 });
            own.Items.Single().Id.ShouldBe(other.Id);
        }
    }
}

[Collection("CrmDeals")]
public class CrmDealsAuthorizationTests : CrmDealsTestBase<CrmDealsSqliteTestModule>
{
    public CrmDealsAuthorizationTests()
    {
        CrmDealsTestFeatureValueProvider.DealsEnabled = true;
    }

    [Fact]
    public async Task Missing_permission_refuses_company_create()
    {
        await Should.ThrowAsync<AbpAuthorizationException>(() =>
            GetRequiredService<ICompanyAppService>().CreateAsync(new CreateUpdateCompanyDto { Name = "Denied" }));
    }

    [Fact]
    public async Task Missing_permission_refuses_deals_and_activities()
    {
        var id = Guid.NewGuid();
        await Should.ThrowAsync<AbpAuthorizationException>(() => GetRequiredService<IDealAppService>().GetAsync(id));
        await Should.ThrowAsync<AbpAuthorizationException>(() => GetRequiredService<IActivityAppService>().GetAsync(id));
        await Should.ThrowAsync<AbpAuthorizationException>(() =>
            GetRequiredService<IPipelineAppService>().GetListAsync(new GetPipelinesInput()));
    }
}

[CollectionDefinition("CrmDeals", DisableParallelization = true)]
public class CrmDealsCollection
{
}

public class CrmDealRouteTests
{
    [Theory]
    [InlineData(typeof(Pages.Companies), "/panel/crm/companies")]
    [InlineData(typeof(Pages.Deals), "/panel/crm/deals")]
    [InlineData(typeof(Pages.DealDetail), "/panel/crm/deals/{DealId:guid}")]
    [InlineData(typeof(Pages.Pipelines), "/panel/admin/crm/pipelines")]
    [InlineData(typeof(Pages.Pipelines), "/panel/crm/pipelines")]
    [InlineData(typeof(Pages.Activities), "/panel/crm/activities")]
    public void Admin_routes_are_registered(Type page, string route)
    {
        page.GetCustomAttributes(typeof(RouteAttribute), inherit: true)
            .Cast<RouteAttribute>()
            .Select(x => x.Template)
            .ShouldContain(route);
    }
}
