using SufiChain.SufiPlatform.Menus.Menus;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Components.ProjectSettings;

public sealed class MenuDropRequest
{
    public MenuItemTreeDto Target { get; init; } = default!;

    public MenuDropPosition Position { get; init; }
}
