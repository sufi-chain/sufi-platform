using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCRM.Activities;
using SufiChain.SufiPlatform.SufiCRM.Companies;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using SufiChain.SufiPlatform.SufiCRM.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using SufiChain.SufiPlatform.UI.Alerts;
using SufiChain.SufiPlatform.UI.BlockUi;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.ExceptionHandling;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.Notifications;
using SufiChain.SufiPlatform.UI.PageToolbars;
using SufiChain.SufiPlatform.UI.Progression;
using SufiChain.SufiPlatform.UI.Users;
using Volo.Abp.Authorization;
using Xunit;
using DealDetailPage = SufiChain.SufiPlatform.SufiCRM.Pages.DealDetail;
using DealPage = SufiChain.SufiPlatform.SufiCRM.Pages.Deals;

namespace SufiChain.SufiPlatform.SufiCRM.Blazor.Tests;

public class DealCompanyPickerTests : BunitContext
{
    private static readonly Guid PipelineId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid StageId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid AcmeId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid NorthwindId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid DealId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    private readonly IDealAppService _deals = Substitute.For<IDealAppService>();
    private readonly IPipelineAppService _pipelines = Substitute.For<IPipelineAppService>();
    private readonly ICompanyAppService _companies = Substitute.For<ICompanyAppService>();
    private readonly IContactAppService _contacts = Substitute.For<IContactAppService>();
    private readonly IActivityAppService _activities = Substitute.For<IActivityAppService>();
    private readonly PageLayoutStub _layout = new();
    private readonly List<DealDto> _boardDeals = [];

    public DealCompanyPickerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton(Substitute.For<ICurrentUserAccessor>());
        Services.AddSingleton(Substitute.For<IUiMessageService>());
        Services.AddSingleton(Substitute.For<IUiNotificationService>());
        Services.AddSingleton(Substitute.For<IAlertManager>());
        Services.AddSingleton(Substitute.For<IBlockUiService>());
        Services.AddSingleton(Substitute.For<IUiPageProgressService>());
        Services.AddSingleton(Substitute.For<IUserExceptionInformer>());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(_layout);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        Services.AddSingleton(_deals);
        Services.AddSingleton(_pipelines);
        Services.AddSingleton(_companies);
        Services.AddSingleton(_contacts);
        Services.AddSingleton(_activities);
        this.AddAuthorization();

        _pipelines.GetListAsync(Arg.Any<GetPipelinesInput>()).Returns(Task.FromResult(new PagedResultDto<PipelineDto>(1,
            new List<PipelineDto>
            {
                new()
                {
                    Id = PipelineId,
                    Name = "Sales",
                    IsDefault = true,
                    Stages = [new StageDto { Id = StageId, PipelineId = PipelineId, Name = "New" }]
                }
            })));
        _deals.GetBoardAsync(PipelineId).Returns(_ => Task.FromResult(new DealBoardDto
        {
            PipelineId = PipelineId,
            PipelineName = "Sales",
            Columns =
            [
                new DealBoardColumnDto
                {
                    StageId = StageId,
                    StageName = "New",
                    Deals = _boardDeals.ToList()
                }
            ]
        }));
        _companies.GetListAsync(Arg.Any<GetCompaniesInput>()).Returns(call =>
        {
            var keyword = call.Arg<GetCompaniesInput>().Keyword;
            var matches = CompanyOptions().Where(company =>
                string.IsNullOrWhiteSpace(keyword) ||
                company.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();
            return Task.FromResult(new PagedResultDto<CompanyDto>(matches.Count, matches));
        });
        _contacts.GetListAsync(Arg.Any<GetContactsInput>())
            .Returns(Task.FromResult(new PagedResultDto<ContactDto>(0, new List<ContactDto>())));
        _deals.CreateAsync(Arg.Any<CreateUpdateDealDto>()).Returns(call =>
        {
            var input = call.Arg<CreateUpdateDealDto>();
            var created = new DealDto
            {
                Id = Guid.NewGuid(),
                Title = input.Title,
                CompanyId = input.CompanyId,
                CompanyName = CompanyName(input.CompanyId),
                PipelineId = PipelineId,
                StageId = StageId,
                Status = DealStatus.Open
            };
            _boardDeals.Add(created);
            return Task.FromResult(created);
        });
    }

    [Fact]
    public void New_deal_picker_saves_the_selected_company_on_the_card()
    {
        Grant(CrmDealPermissions.Deals.Default, CrmDealPermissions.Deals.Create, CrmDealPermissions.Deals.Edit, CrmDealPermissions.Companies.Default);
        var cut = RenderBoard();
        var toolbar = RenderToolbar(cut);

        ClickButton(toolbar, "NewDeal");
        WaitUntil(cut, EditorOpen);
        _companies.Received(1).GetListAsync(Arg.Is<GetCompaniesInput>(input =>
            input.MaxResultCount == LimitedResultRequestDto.MaxMaxResultCount &&
            string.IsNullOrWhiteSpace(input.Keyword)));

        cut.Find("#crm-deal-company").Click();
        cut.Find("input.sb-select-search__input").ShouldNotBeNull();
        ClickOption(cut, "Acme Ltd");
        SetTitle(cut, "With company");
        ClickButton(cut, "Save");

        cut.WaitForAssertion(() =>
        {
            _deals.Received(1).CreateAsync(Arg.Is<CreateUpdateDealDto>(dto =>
                dto.Title == "With company" && dto.CompanyId == AcmeId));
            cut.Find("[data-deal-id]").TextContent.ShouldContain("Acme Ltd");
        });
    }

    [Fact]
    public void Picker_keyword_filter_hides_other_companies()
    {
        Grant(CrmDealPermissions.Deals.Default, CrmDealPermissions.Deals.Create, CrmDealPermissions.Companies.Default);
        var cut = RenderBoard();
        var toolbar = RenderToolbar(cut);

        ClickButton(toolbar, "NewDeal");
        WaitUntil(cut, EditorOpen);
        cut.Find("#crm-deal-company").Click();
        cut.Find("input.sb-select-search__input").Input("North");

        var options = cut.FindAll("button.sb-select-option").Select(option => option.TextContent.Trim()).ToList();
        options.ShouldContain("Northwind");
        options.ShouldNotContain("Acme Ltd");
    }

    [Fact]
    public void New_deal_without_a_company_keeps_company_id_null()
    {
        Grant(CrmDealPermissions.Deals.Default, CrmDealPermissions.Deals.Create, CrmDealPermissions.Deals.Edit, CrmDealPermissions.Companies.Default);
        var cut = RenderBoard();
        var toolbar = RenderToolbar(cut);

        ClickButton(toolbar, "NewDeal");
        WaitUntil(cut, EditorOpen);
        SetTitle(cut, "No company");
        ClickButton(cut, "Save");

        cut.WaitForAssertion(() =>
        {
            _deals.Received(1).CreateAsync(Arg.Is<CreateUpdateDealDto>(dto =>
                dto.Title == "No company" && dto.CompanyId == null));
            cut.Find("[data-deal-id]").TextContent.ShouldContain("-");
        });
    }

    [Fact]
    public void New_deal_without_companies_permission_still_saves()
    {
        Grant(CrmDealPermissions.Deals.Default, CrmDealPermissions.Deals.Create);
        var cut = RenderBoard();
        var toolbar = RenderToolbar(cut);

        ClickButton(toolbar, "NewDeal");
        WaitUntil(cut, EditorOpen);
        _companies.DidNotReceive().GetListAsync(Arg.Any<GetCompaniesInput>());
        SetTitle(cut, "Still saved");
        ClickButton(cut, "Save");

        cut.WaitForAssertion(() =>
            _deals.Received(1).CreateAsync(Arg.Is<CreateUpdateDealDto>(dto =>
                dto.Title == "Still saved" && dto.CompanyId == null)));
    }

    [Fact]
    public void New_deal_button_follows_deals_create_permission()
    {
        Grant(CrmDealPermissions.Deals.Default);
        var cut = RenderBoard();
        var toolbar = RenderToolbar(cut);

        toolbar.WaitForAssertion(() => toolbar.FindAll("button").Any(button => button.TextContent.Contains("Refresh", StringComparison.Ordinal)).ShouldBeTrue());
        toolbar.FindAll("button").ShouldNotContain(button => button.TextContent.Contains("NewDeal", StringComparison.Ordinal));
    }

    [Fact]
    public void Detail_shows_company_and_edit_can_change_or_clear_it()
    {
        Grant(CrmDealPermissions.Deals.Default, CrmDealPermissions.Deals.Edit, CrmDealPermissions.Companies.Default);
        var deal = new DealDto
        {
            Id = DealId,
            Title = "With company",
            CompanyId = AcmeId,
            CompanyName = "Acme Ltd",
            PipelineId = PipelineId,
            StageId = StageId,
            Status = DealStatus.Open
        };
        _deals.GetAsync(DealId).Returns(_ => Task.FromResult(deal));
        _deals.UpdateAsync(DealId, Arg.Any<CreateUpdateDealDto>()).Returns(call =>
        {
            var input = call.Arg<CreateUpdateDealDto>();
            deal.Title = input.Title;
            deal.CompanyId = input.CompanyId;
            deal.CompanyName = CompanyName(input.CompanyId);
            deal.Status = input.Status;
            return Task.FromResult(deal);
        });
        _pipelines.GetAsync(PipelineId).Returns(Task.FromResult(new PipelineDto
        {
            Id = PipelineId,
            Name = "Sales",
            Stages = [new StageDto { Id = StageId, PipelineId = PipelineId, Name = "New" }]
        }));
        _activities.GetListAsync(Arg.Any<GetActivitiesInput>())
            .Returns(Task.FromResult(new PagedResultDto<ActivityDto>(0, new List<ActivityDto>())));

        var cut = RenderDetail();
        var toolbar = RenderToolbar(cut);
        cut.WaitForAssertion(() =>
            cut.Find("#crm-deal-company-value").TextContent.Trim().ShouldBe("Acme Ltd"));

        cut.Find("#crm-deal-company").Click();
        ClickOption(cut, "Northwind");
        ClickButton(toolbar, "Save");
        cut.WaitForAssertion(() =>
        {
            _deals.Received().UpdateAsync(DealId, Arg.Is<CreateUpdateDealDto>(dto => dto.CompanyId == NorthwindId));
            cut.Find("#crm-deal-company-value").TextContent.Trim().ShouldBe("Northwind");
        });

        cut.Find("button.sb-select-trigger__clear").Click();
        ClickButton(toolbar, "Save");
        cut.WaitForAssertion(() =>
        {
            _deals.Received().UpdateAsync(DealId, Arg.Is<CreateUpdateDealDto>(dto => dto.CompanyId == null));
            cut.Find("#crm-deal-company-value").TextContent.Trim().ShouldBe("OptionalCompany");
        });
    }

    [Fact]
    public void Detail_without_edit_shows_the_company_and_hides_the_picker()
    {
        Grant(CrmDealPermissions.Deals.Default, CrmDealPermissions.Companies.Default);
        _deals.GetAsync(DealId).Returns(Task.FromResult(new DealDto
        {
            Id = DealId,
            Title = "With company",
            CompanyId = AcmeId,
            CompanyName = "Acme Ltd",
            PipelineId = PipelineId,
            StageId = StageId,
            Status = DealStatus.Open
        }));
        _pipelines.GetAsync(PipelineId).Returns(Task.FromResult(new PipelineDto
        {
            Id = PipelineId,
            Name = "Sales",
            Stages = [new StageDto { Id = StageId, PipelineId = PipelineId, Name = "New" }]
        }));
        _activities.GetListAsync(Arg.Any<GetActivitiesInput>())
            .Returns(Task.FromResult(new PagedResultDto<ActivityDto>(0, new List<ActivityDto>())));

        var cut = RenderDetail();

        cut.WaitForAssertion(() =>
        {
            var readout = cut.FindAll(".crm-deal__readout").First();
            readout.QuerySelector(".crm-deal__kicker")!.TextContent.Trim().ShouldBe("Company");
            readout.QuerySelector(".crm-deal__readout-value")!.TextContent.Trim().ShouldBe("Acme Ltd");
        });
        cut.FindAll("#crm-deal-company").ShouldBeEmpty();
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Contains("Save", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DealsBoard_DropCardOnOtherStage_CallsMoveToStage()
    {
        var wonStageId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        var dealId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Grant(CrmDealPermissions.Deals.Default, CrmDealPermissions.Deals.Edit);
        _deals.GetBoardAsync(PipelineId).Returns(Task.FromResult(new DealBoardDto
        {
            PipelineId = PipelineId,
            PipelineName = "Sales",
            Columns =
            [
                new DealBoardColumnDto
                {
                    StageId = StageId,
                    StageName = "New",
                    Deals = [new DealDto { Id = dealId, Title = "QA Deal", StageId = StageId, PipelineId = PipelineId }]
                },
                new DealBoardColumnDto
                {
                    StageId = wonStageId,
                    StageName = "Won",
                    Deals = []
                }
            ]
        }));
        _deals.MoveToStageAsync(dealId, Arg.Any<MoveDealStageInput>())
            .Returns(Task.FromResult(new DealDto { Id = dealId, Title = "QA Deal", StageId = wonStageId }));

        var cut = RenderBoard();
        cut.WaitForAssertion(() => cut.Find(".sb-draggable-item"));
        await cut.Find(".sb-draggable-item").TriggerEventAsync("ondragstart", new DragEventArgs());
        await cut.FindAll(".sb-dropzone")[1].TriggerEventAsync("ondrop", new DragEventArgs());

        cut.WaitForAssertion(() =>
            _deals.Received(1).MoveToStageAsync(dealId, Arg.Is<MoveDealStageInput>(input => input.StageId == wonStageId)));
    }

    [Fact]
    public async Task DealsBoard_StatusSwitch_DropStillCallsMoveToStage()
    {
        var dealId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var wonStageId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        Grant(CrmDealPermissions.Deals.Default, CrmDealPermissions.Deals.Edit);
        _pipelines.GetAsync(PipelineId).Returns(Task.FromResult(new PipelineDto
        {
            Id = PipelineId,
            Name = "Sales",
            Stages =
            [
                new StageDto { Id = StageId, PipelineId = PipelineId, Name = "New", SortOrder = 0 },
                new StageDto { Id = wonStageId, PipelineId = PipelineId, Name = "Won", SortOrder = 1 }
            ]
        }));
        _deals.GetListAsync(Arg.Any<GetDealsInput>()).Returns(call =>
        {
            var status = call.Arg<GetDealsInput>().Status;
            var deals = status == DealStatus.Won
                ? new List<DealDto>
                {
                    new()
                    {
                        Id = dealId,
                        Title = "QA Deal",
                        StageId = StageId,
                        PipelineId = PipelineId,
                        Status = DealStatus.Won
                    }
                }
                : [];
            return Task.FromResult(new PagedResultDto<DealDto>(deals.Count, deals));
        });
        _deals.MoveToStageAsync(dealId, Arg.Any<MoveDealStageInput>())
            .Returns(Task.FromResult(new DealDto { Id = dealId, Title = "QA Deal", StageId = wonStageId, Status = DealStatus.Won }));

        var cut = RenderBoard();
        ClickButton(cut, "Won");
        cut.WaitForAssertion(() => cut.Find("[data-deal-id]").TextContent.ShouldContain("QA Deal"));
        await cut.Find(".sb-draggable-item").TriggerEventAsync("ondragstart", new DragEventArgs());
        await cut.FindAll(".sb-dropzone")[1].TriggerEventAsync("ondrop", new DragEventArgs());

        cut.WaitForAssertion(() =>
            _deals.Received(1).MoveToStageAsync(dealId, Arg.Is<MoveDealStageInput>(input => input.StageId == wonStageId)));
    }

    [Fact]
    public async Task DealsBoard_DropWithoutSession_ShowsDealDropFailed()
    {
        Grant(CrmDealPermissions.Deals.Default, CrmDealPermissions.Deals.Edit);
        var cut = RenderBoard();
        cut.WaitForAssertion(() => cut.Find(".sb-dropzone"));

        await cut.Find(".sb-dropzone").TriggerEventAsync("ondrop", new DragEventArgs());

        var messages = ((IServiceProvider)Services).GetRequiredService<IUiMessageService>();
        await messages.Received(1).ErrorAsync(
            Arg.Is<string>(text => text.Contains("DealDropFailed", StringComparison.Ordinal)),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
    }

    [Fact]
    public void DealDetail_TypeSubject_MultipleCharacters_AllKept()
    {
        var cut = RenderActivityDetail();
        TypeField(cut, "ActivitySubject", "Call back");
        FieldValue(cut, "ActivitySubject").ShouldBe("Call back");
        BoundString(cut, "_activitySubject").ShouldBe("Call back");
    }

    [Fact]
    public void DealDetail_TypeNotes_MultipleCharacters_AllKept()
    {
        var cut = RenderActivityDetail();
        TypeField(cut, "ActivityBody", "Call the buyer tomorrow");
        FieldValue(cut, "ActivityBody").ShouldBe("Call the buyer tomorrow");
        BoundString(cut, "_activityBody").ShouldBe("Call the buyer tomorrow");
    }

    [Fact]
    public void DealDetail_AddActivity_SavesFullSubjectAndNotes()
    {
        var cut = RenderActivityDetail();
        TypeField(cut, "ActivitySubject", "Call back");
        TypeField(cut, "ActivityBody", "Call the buyer tomorrow");
        ClickButton(cut, "NewActivity");

        cut.WaitForAssertion(() =>
            _activities.Received(1).CreateAsync(Arg.Is<CreateUpdateActivityDto>(dto =>
                dto.Subject == "Call back" && dto.Body == "Call the buyer tomorrow")));
    }

    [Fact]
    public void DealDetail_NoActivitiesCreate_FormHidden()
    {
        Grant(CrmDealPermissions.Deals.Default);
        PrepareDeal();
        var cut = RenderDetail();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("DealTitle"));
        cut.FindAll("label").ShouldNotContain(label => label.TextContent.Contains("ActivitySubject", StringComparison.Ordinal));
    }

    [Fact]
    public void DealDetail_TitleField_Unchanged()
    {
        var cut = RenderActivityDetail();
        TypeField(cut, "DealTitle", "Renewal");
        FieldValue(cut, "DealTitle").ShouldBe("Renewal");
    }

    [Fact]
    public void Company_picker_labels_exist_in_fa_and_en()
    {
        var assembly = typeof(CrmResource).Assembly;
        foreach (var culture in new[] { "en", "fa" })
        {
            var name = assembly.GetManifestResourceNames().Single(resource =>
                resource.EndsWith($".{culture}.json", StringComparison.OrdinalIgnoreCase));
            using var stream = assembly.GetManifestResourceStream(name);
            using var reader = new StreamReader(stream!);
            var json = reader.ReadToEnd();
            json.ShouldContain("\"Company\":");
            json.ShouldContain("\"OptionalCompany\":");
            json.ShouldContain("\"NoCompany\":");
        }
    }

    private IRenderedComponent<DealPage> RenderBoard()
    {
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        return Render<DealPage>();
    }

    private IRenderedComponent<DealDetailPage> RenderDetail()
    {
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        return Render<DealDetailPage>(parameters => parameters.Add(component => component.DealId, DealId));
    }

    private IRenderedComponent<DealDetailPage> RenderActivityDetail()
    {
        Grant(
            CrmDealPermissions.Deals.Default,
            CrmDealPermissions.Deals.Edit,
            CrmDealPermissions.Activities.Create);
        PrepareDeal();
        _activities.CreateAsync(Arg.Any<CreateUpdateActivityDto>())
            .Returns(call => Task.FromResult(new ActivityDto
            {
                Subject = call.Arg<CreateUpdateActivityDto>().Subject,
                Body = call.Arg<CreateUpdateActivityDto>().Body
            }));
        return RenderDetail();
    }

    private void PrepareDeal()
    {
        _deals.GetAsync(DealId).Returns(Task.FromResult(new DealDto
        {
            Id = DealId,
            Title = "QA Deal",
            PipelineId = PipelineId,
            StageId = StageId,
            Status = DealStatus.Open
        }));
        _pipelines.GetAsync(PipelineId).Returns(Task.FromResult(new PipelineDto
        {
            Id = PipelineId,
            Name = "Sales",
            Stages = [new StageDto { Id = StageId, PipelineId = PipelineId, Name = "New" }]
        }));
        _activities.GetListAsync(Arg.Any<GetActivitiesInput>())
            .Returns(Task.FromResult(new PagedResultDto<ActivityDto>(0, new List<ActivityDto>())));
    }

    private static void TypeField(IRenderedComponent<DealDetailPage> cut, string label, string text)
    {
        cut.WaitForAssertion(() => FindField(cut, label));
        var typed = string.Empty;
        foreach (var character in text)
        {
            typed += character;
            FindField(cut, label).Change(typed);
            Rerender(cut);
        }
    }

    private static void Rerender(IRenderedComponent<DealDetailPage> cut)
    {
        var stateHasChanged = typeof(ComponentBase).GetMethod(
            "StateHasChanged",
            BindingFlags.Instance | BindingFlags.NonPublic);
        cut.InvokeAsync(() => stateHasChanged!.Invoke(cut.Instance, null)).GetAwaiter().GetResult();
    }

    private static string BoundString(IRenderedComponent<DealDetailPage> cut, string fieldName)
    {
        var field = typeof(DealDetailPage).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        return field?.GetValue(cut.Instance) as string ?? string.Empty;
    }

    private static string FieldValue(IRenderedComponent<DealDetailPage> cut, string label) =>
        cut.FindComponents<SbTextField<string>>()
            .Select(field => field.Instance)
            .First(field => field.Label == label)
            .CurrentText ?? string.Empty;

    private static AngleSharp.Dom.IElement FindField(IRenderedComponent<DealDetailPage> cut, string label)
    {
        var caption = cut.FindAll("label").First(item => item.TextContent.Contains(label, StringComparison.Ordinal));
        return caption.ParentElement!.QuerySelector("input, textarea")
            ?? throw new InvalidOperationException($"No editor for {label}.");
    }

    private void Grant(params string[] permissions)
    {
        Services.RemoveAll<IAuthorizationService>();
        Services.AddSingleton<IAuthorizationService>(new GrantingAuthorizationService(permissions));
    }

    private IRenderedComponent<FragmentHost> RenderToolbar<T>(IRenderedComponent<T> page)
        where T : Microsoft.AspNetCore.Components.IComponent
    {
        page.WaitForAssertion(() => (_layout.ToolbarContent is RenderFragment).ShouldBeTrue());
        var fragment = (RenderFragment)_layout.ToolbarContent!;
        return Render<FragmentHost>(parameters => parameters.Add(host => host.ChildContent, fragment));
    }

    private static void ClickButton<T>(IRenderedComponent<T> cut, string text)
        where T : Microsoft.AspNetCore.Components.IComponent =>
        cut.FindAll("button").First(button => button.TextContent.Contains(text, StringComparison.Ordinal)).Click();

    private static void ClickOption<T>(IRenderedComponent<T> cut, string text)
        where T : Microsoft.AspNetCore.Components.IComponent =>
        cut.FindAll("button.sb-select-option").First(option => option.TextContent.Contains(text, StringComparison.Ordinal)).Click();

    private static void SetTitle(IRenderedComponent<DealPage> cut, string title)
    {
        var label = cut.FindAll("label").First(item => item.TextContent.Contains("DealTitle", StringComparison.Ordinal));
        label.ParentElement!.QuerySelector("input")!.Change(title);
    }

    private static void WaitUntil(IRenderedComponent<DealPage> cut, Func<DealPage, bool> predicate) =>
        cut.WaitForAssertion(() => predicate(cut.Instance).ShouldBeTrue());

    private static bool EditorOpen(DealPage page) =>
        (bool)typeof(DealPage).GetField("_editorOpen", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page)!;

    private static List<CompanyDto> CompanyOptions() =>
    [
        new() { Id = AcmeId, Name = "Acme Ltd" },
        new() { Id = NorthwindId, Name = "Northwind" }
    ];

    private static string? CompanyName(Guid? companyId) => companyId switch
    {
        var id when id == AcmeId => "Acme Ltd",
        var id when id == NorthwindId => "Northwind",
        _ => null
    };

    private sealed class FragmentHost : ComponentBase
    {
        [Parameter] public RenderFragment? ChildContent { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.AddContent(0, ChildContent);
        }
    }

    private sealed class PageLayoutStub : IPageLayout
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public string? Title { get; set; }

        public string? Subtitle { get; set; }

        public ObservableCollection<BreadcrumbItem> BreadcrumbItems { get; } = new();

        public ObservableCollection<PageToolbarItem> ToolbarItems { get; } = new();

        public object? ToolbarContent { get; set; }

        public void Reset()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
        }
    }

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        private readonly HashSet<string> _granted;

        public GrantingAuthorizationService(params string[] granted) =>
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);

        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity("test"));

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements)
        {
            var granted = requirements.All(requirement =>
            {
                var policyName = requirement.GetType().GetProperty("PolicyName")?.GetValue(requirement) as string;
                return policyName is not null && _granted.Contains(policyName);
            });
            return Task.FromResult(granted ? AuthorizationResult.Success() : AuthorizationResult.Failed());
        }

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(_granted.Contains(policyName) ? AuthorizationResult.Success() : AuthorizationResult.Failed());
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => KeyLocalizer.Instance;

        public IStringLocalizer Create(string baseName, string location) => KeyLocalizer.Instance;
    }

    private sealed class KeyLocalizer : IStringLocalizer
    {
        public static readonly KeyLocalizer Instance = new();

        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(System.Globalization.CultureInfo.InvariantCulture, name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(System.Globalization.CultureInfo.InvariantCulture, name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class HostTenant : ICurrentTenant
    {
        public bool IsAvailable => false;

        public Guid? Id => null;

        public string? Name => null;

        public IDisposable Change(Guid? id, string? name = null) => new Noop();

        private sealed class Noop : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}
