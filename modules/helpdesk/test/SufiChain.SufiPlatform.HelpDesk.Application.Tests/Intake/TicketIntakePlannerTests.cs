using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class TicketIntakePlannerTests
{
    private static readonly Guid RootId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    private static readonly Guid ChildId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2");
    private static readonly Guid OtherId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3");
    private static readonly Guid GlobalCategoryId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
    private static readonly Guid RootCategoryId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");
    private static readonly Guid OtherCategoryId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb3");
    private static readonly Guid SpecificFormId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc1");
    private static readonly Guid CategoryFormId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc2");
    private static readonly Guid OuFormId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc3");
    private static readonly Guid DefaultFormId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc4");
    private static readonly Guid LaterDefaultFormId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc5");

    [Fact]
    public void An_unconfigured_profile_does_not_ask_for_intake()
    {
        TicketIntakePlanner.IsConfigured(null).ShouldBeFalse();
        var profile = Profile(ou: false, category: false, form: false);

        TicketIntakePlanner.IsConfigured(profile).ShouldBeFalse();
        TicketIntakePlanner.IsRequired(profile, Units(), Categories(), Bindings()).ShouldBeFalse();
        TicketIntakePlanner.Next(profile, Units(), Categories(), Bindings(), null, null, false).ShouldBeNull();
    }

    [Fact]
    public void Organization_unit_subtree_includes_the_root_and_code_descendants_only()
    {
        var profile = Profile(ou: true, category: false, form: false);
        profile.SetOrganizationUnits(TicketIntakeOuMode.Subtree, RootId, new[] { OtherId });

        var visible = TicketIntakePlanner.VisibleOrganizationUnits(profile, Units());

        visible.Select(choice => choice.Value).ShouldBe(new[] { RootId.ToString("D"), ChildId.ToString("D") });
    }

    [Fact]
    public void Organization_unit_selection_lists_only_units_that_exist()
    {
        var profile = Profile(ou: true, category: false, form: false);
        profile.SetOrganizationUnits(TicketIntakeOuMode.Selection, RootId, new[] { OtherId, Guid.NewGuid() });

        var visible = TicketIntakePlanner.VisibleOrganizationUnits(profile, Units());

        visible.Select(choice => Guid.Parse(choice.Value)).ShouldBe(new[] { OtherId });
        profile.OuRootId.ShouldBeNull();
    }

    [Fact]
    public void Categories_follow_the_chosen_unit_and_keep_globals()
    {
        var profile = Profile(ou: true, category: true, form: false);
        var forRoot = TicketIntakePlanner.VisibleCategories(profile, Categories(), RootId);
        var withoutOuStep = Profile(ou: false, category: true, form: false);

        forRoot.Select(choice => Guid.Parse(choice.Value)).ShouldBe(new[] { GlobalCategoryId, RootCategoryId });
        TicketIntakePlanner.VisibleCategories(withoutOuStep, Categories(), organizationUnitId: null)
            .Select(choice => Guid.Parse(choice.Value))
            .ShouldBe(new[] { GlobalCategoryId, RootCategoryId, OtherCategoryId });
    }

    [Fact]
    public void Form_resolution_prefers_the_most_specific_binding_then_sort_order()
    {
        var profile = Profile(ou: true, category: true, form: true);
        var bindings = Bindings();

        TicketIntakePlanner.ResolveForm(profile, bindings, RootId, RootCategoryId).ShouldBe(SpecificFormId);
        TicketIntakePlanner.ResolveForm(profile, bindings, OtherId, GlobalCategoryId).ShouldBe(CategoryFormId);
        TicketIntakePlanner.ResolveForm(profile, bindings, RootId, null).ShouldBe(OuFormId);
        TicketIntakePlanner.ResolveForm(profile, bindings, null, null).ShouldBe(DefaultFormId);
        TicketIntakePlanner.ResolveForm(Profile(ou: false, category: false, form: false), bindings, RootId, RootCategoryId)
            .ShouldBeNull();
    }

    [Fact]
    public void The_question_engine_accepts_a_listed_choice_and_rejects_an_unknown_one()
    {
        var step = new TicketIntakeStep(
            TicketIntakePlanner.OrganizationUnitStepKey,
            new[] { new TicketIntakeChoice(RootId.ToString("D"), "Root") },
            formDefinitionId: null);

        TicketIntakePlanner.EnsureChoice(step, RootId.ToString("D"));

        var rejected = Should.Throw<BusinessException>(() => TicketIntakePlanner.EnsureChoice(step, OtherId.ToString("D")));
        rejected.Code.ShouldBe(TicketingErrorCodes.IntakeAnswerRejected);
    }

    [Fact]
    public void An_enabled_organization_unit_step_stays_next_when_no_unit_is_visible()
    {
        var profile = Profile(ou: true, category: false, form: false);
        var step = TicketIntakePlanner.Next(
            profile,
            Array.Empty<TicketIntakeOrganizationUnit>(),
            Categories(),
            Bindings(),
            organizationUnitId: null,
            categoryId: null,
            formCompleted: false);

        step.ShouldNotBeNull();
        step!.Key.ShouldBe(TicketIntakePlanner.OrganizationUnitStepKey);
        step.Options.ShouldBeEmpty();
    }

    [Fact]
    public void Steps_run_organization_unit_then_category_then_form()
    {
        var profile = Profile(ou: true, category: true, form: true);
        profile.SetOrganizationUnits(TicketIntakeOuMode.Selection, null, new[] { RootId });
        var units = Units();
        var categories = Categories();
        var bindings = Bindings();

        TicketIntakePlanner.Next(profile, units, categories, bindings, null, null, false)!
            .Key.ShouldBe(TicketIntakePlanner.OrganizationUnitStepKey);
        TicketIntakePlanner.Next(profile, units, categories, bindings, RootId, null, false)!
            .Key.ShouldBe(TicketIntakePlanner.CategoryStepKey);
        var form = TicketIntakePlanner.Next(profile, units, categories, bindings, RootId, RootCategoryId, false);
        form!.Key.ShouldBe(TicketIntakePlanner.FormStepKey);
        form.FormDefinitionId.ShouldBe(SpecificFormId);
        TicketIntakePlanner.Next(profile, units, categories, bindings, RootId, RootCategoryId, formCompleted: true)
            .ShouldBeNull();
    }

    [Fact]
    public void Intake_is_required_only_when_an_enabled_step_can_be_asked()
    {
        var units = Units();
        var categories = Categories();
        var bindings = Bindings();
        var ouOnly = Profile(ou: true, category: false, form: false);
        var categoryOnly = Profile(ou: false, category: true, form: false);
        var emptyCategories = Profile(ou: false, category: true, form: false);
        var formOnly = Profile(ou: false, category: false, form: true);
        var formWithoutDefault = Profile(ou: false, category: false, form: true);

        TicketIntakePlanner.IsRequired(ouOnly, Array.Empty<TicketIntakeOrganizationUnit>(), categories, bindings).ShouldBeTrue();
        TicketIntakePlanner.IsRequired(categoryOnly, units, categories, bindings).ShouldBeTrue();
        TicketIntakePlanner.IsRequired(emptyCategories, units, Array.Empty<TicketIntakeCategory>(), bindings).ShouldBeFalse();
        TicketIntakePlanner.IsRequired(formOnly, units, categories, bindings).ShouldBeTrue();
        TicketIntakePlanner.IsRequired(formWithoutDefault, units, categories, bindings.Where(binding => binding.OrganizationUnitId != null || binding.CategoryId != null).ToList())
            .ShouldBeFalse();
    }

    [Fact]
    public void A_draft_accepts_only_its_owner()
    {
        var owner = Guid.NewGuid();
        var draft = new TicketIntakeDraft(Guid.NewGuid(), Guid.NewGuid(), owner, anonymousVisitorId: null, tenantId: null);
        var visitor = new TicketIntakeDraft(Guid.NewGuid(), Guid.NewGuid(), ownerUserId: null, anonymousVisitorId: "visitor-1", tenantId: null);

        draft.EnsureCaller(owner, anonymousVisitorId: "someone-else");
        visitor.EnsureCaller(currentUserId: null, anonymousVisitorId: "visitor-1");

        Should.Throw<BusinessException>(() => draft.EnsureCaller(Guid.NewGuid(), null))
            .Code.ShouldBe(TicketingErrorCodes.IntakeNotOwned);
        Should.Throw<BusinessException>(() => visitor.EnsureCaller(null, "visitor-2"))
            .Code.ShouldBe(TicketingErrorCodes.IntakeNotOwned);
        Should.Throw<BusinessException>(() => new TicketIntakeDraft(Guid.NewGuid(), Guid.NewGuid(), null, null, null))
            .Code.ShouldBe(TicketingErrorCodes.IntakeCallerRequired);
    }

    private static TicketIntakeProfile Profile(bool ou, bool category, bool form)
    {
        var profile = new TicketIntakeProfile(Guid.NewGuid(), Guid.NewGuid(), tenantId: null);
        profile.SetSteps(ou, category, form);
        return profile;
    }

    private static List<TicketIntakeOrganizationUnit> Units() =>
    [
        new(RootId, null, "00001", "Root"),
        new(ChildId, RootId, "00001.00002", "Child"),
        new(OtherId, null, "00002", "Other")
    ];

    private static List<TicketIntakeCategory> Categories() =>
    [
        new(GlobalCategoryId, Guid.NewGuid(), "Global", true, 1, null, null),
        new(RootCategoryId, Guid.NewGuid(), "Root only", true, 2, RootId, null),
        new(OtherCategoryId, Guid.NewGuid(), "Other only", true, 3, OtherId, null)
    ];

    private static List<TicketIntakeFormBinding> Bindings() =>
    [
        new(Guid.Parse("dddddddd-dddd-dddd-dddd-ddddddddddd2"), Guid.NewGuid(), null, null, LaterDefaultFormId, 2, null),
        new(Guid.Parse("dddddddd-dddd-dddd-dddd-ddddddddddd1"), Guid.NewGuid(), null, null, DefaultFormId, 1, null),
        new(Guid.Parse("dddddddd-dddd-dddd-dddd-ddddddddddd3"), Guid.NewGuid(), RootId, null, OuFormId, 1, null),
        new(Guid.Parse("dddddddd-dddd-dddd-dddd-ddddddddddd4"), Guid.NewGuid(), null, GlobalCategoryId, CategoryFormId, 1, null),
        new(Guid.Parse("dddddddd-dddd-dddd-dddd-ddddddddddd5"), Guid.NewGuid(), RootId, RootCategoryId, SpecificFormId, 5, null)
    ];
}
