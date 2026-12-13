using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Categories;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public class KnowledgeBaseCategoryLimitsTests
{
    [Fact]
    public void Category_name_and_slug_stop_at_the_knowledge_base_limits()
    {
        KnowledgeBaseCategoryLimits.Applies(KnowledgeBaseConsts.CategoryMenuContextType, KnowledgeBaseConsts.CategoryMenuName).ShouldBeTrue();
        KnowledgeBaseCategoryLimits.Applies("SufiMenus.Site", "Main").ShouldBeFalse();

        KnowledgeBaseCategoryLimits.Ensure(
            new string('a', KnowledgeBaseConsts.MaxCategoryNameLength),
            new string('b', KnowledgeBaseConsts.MaxCategorySlugLength));

        var name = Should.Throw<BusinessException>(() =>
            KnowledgeBaseCategoryLimits.Ensure(new string('a', KnowledgeBaseConsts.MaxCategoryNameLength + 1), "ok"));
        name.Code.ShouldBe(KnowledgeBaseErrorCodes.CategoryNameTooLong);

        var slug = Should.Throw<BusinessException>(() =>
            KnowledgeBaseCategoryLimits.Ensure("ok", new string('b', KnowledgeBaseConsts.MaxCategorySlugLength + 1)));
        slug.Code.ShouldBe(KnowledgeBaseErrorCodes.CategorySlugTooLong);
    }

    [Fact]
    public void Category_dto_rejects_a_name_or_slug_past_the_limit()
    {
        Valid(new string('a', KnowledgeBaseConsts.MaxCategoryNameLength), new string('b', KnowledgeBaseConsts.MaxCategorySlugLength))
            .ShouldBeTrue();
        Valid(new string('a', KnowledgeBaseConsts.MaxCategoryNameLength + 1), "ok").ShouldBeFalse();
        Valid("ok", new string('b', KnowledgeBaseConsts.MaxCategorySlugLength + 1)).ShouldBeFalse();

        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = File.ReadAllText(FindLocalization(culture));
            json.ShouldContain("KnowledgeBase:CategoryNameTooLong");
            json.ShouldContain("KnowledgeBase:CategorySlugTooLong");
        }

        var dialog = File.ReadAllText(FindFile(
            "modules",
            "helpdesk",
            "src",
            "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor",
            "Components",
            "ProjectSettings",
            "CategoryNavigationTab.razor"));
        var dialogCode = File.ReadAllText(FindFile(
            "modules",
            "helpdesk",
            "src",
            "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor",
            "Components",
            "ProjectSettings",
            "CategoryNavigationTab.razor.cs"));
        dialog.ShouldContain("_lengthError");
        dialog.ShouldNotContain("maxlength=");
        dialogCode.ShouldContain("KnowledgeBase:CategoryNameTooLong");
        dialogCode.ShouldContain("KnowledgeBase:CategorySlugTooLong");
    }

    private static bool Valid(string name, string slug)
    {
        var input = new KnowledgeBaseCategoryMenuItemInput
        {
            DisplayName = name,
            Slug = slug
        };
        return Validator.TryValidateObject(input, new ValidationContext(input), new List<ValidationResult>(), validateAllProperties: true);
    }

    private static string FindLocalization(string culture)
    {
        return FindFile(
            "modules",
            "helpdesk",
            "src",
            "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Domain.Shared",
            "Localization",
            "KnowledgeBase",
            culture + ".json");
    }

    private static string FindFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
