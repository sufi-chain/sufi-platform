# Menu Management Usage

Menu Management stores menus and menu items and serves them to admin and public hosts.

## Application services

- `IMenuAppService`
- `IMenuItemAppService`
- `IPublicMenuAppService`

## Blazor routes

- `/panel/admin/menu-management/menus`
- `/panel/admin/menu-management/menus/{MenuId:guid}/items`
- `/panel/admin/menu-management/menus/{MenuId:guid}/items/{ItemId:guid}`
- `/panel/admin/menu-management/menus/{MenuId:guid}/items/new`

Permission names for those screens are in [Permissions](permissions.md).