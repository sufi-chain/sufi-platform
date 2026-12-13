namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

/// <summary>
/// A selectable entry on the collapsed <see cref="ChatContextRail"/> icon strip.
/// Selecting an item expands the rail and reports its <see cref="Key"/> so the host
/// can swap the panel content.
/// </summary>
/// <param name="Key">Stable identifier reported through <c>ActiveItemKeyChanged</c>.</param>
/// <param name="Icon">Sufi icon name.</param>
/// <param name="Label">Accessible name and tooltip.</param>
public sealed record ChatContextRailItem(string Key, string Icon, string Label);
