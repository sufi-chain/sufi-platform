# Menu Management Features

Menu Management stores menus and menu items and serves them to admin and public hosts.

## Implemented surface

- `IMenuAppService`
- `IMenuItemAppService`
- `IPublicMenuAppService`

## Routes

- `/panel/admin/menu-management/menus`
- `/panel/admin/menu-management/menus/{MenuId:guid}/items`
- `/panel/admin/menu-management/menus/{MenuId:guid}/items/{ItemId:guid}`
- `/panel/admin/menu-management/menus/{MenuId:guid}/items/new`

## Feature names

- This module does not declare a dotted feature name in a `*Feature*.cs` file.