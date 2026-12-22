using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.Menus.EntityFrameworkCore;
using SufiChain.SufiPlatform.Menus.Menus;
using Xunit;

namespace SufiChain.SufiPlatform.Menus;

public class MenuUniqueIndexTests
{
    [Fact]
    public void Menu_name_and_item_slug_unique_indexes_filter_soft_deleted_rows()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiMenus();

        var menu = builder.Model.FindEntityType(typeof(Menu));
        menu.ShouldNotBeNull();
        var menuIndex = menu!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "ContextType", "ContextId", "Name" }));
        menuIndex.GetFilter().ShouldBe("[IsDeleted] = 0");

        var item = builder.Model.FindEntityType(typeof(MenuItem));
        item.ShouldNotBeNull();
        var itemIndex = item!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "MenuId", "Slug" }));
        itemIndex.GetFilter().ShouldBe("[IsDeleted] = 0");
    }
}
