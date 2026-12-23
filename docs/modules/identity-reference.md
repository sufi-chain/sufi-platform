# Identity Module Reference

**SufiChain.SufiPlatform.Identity.Blazor** provides user and role management UI and is a reference implementation for Sufi Platform modules.

## Scope

- **Users**: List (with search, paging), create, edit, delete. Permission-based access.
- **Roles**: List, create, edit, delete.
- **Organization units** and **security logs**.
- **Menus**: Identity group under administration.
- **Backend**: Identity application contracts and services.

## Layout

- **Pages**: UserManagement, UserCreate, UserEdit, RoleManagement, OrganizationUnitManagement, SecurityLogManagement.
- **Components**: RoleCreateModal, RoleEditModal, OUCreateModal, OUEditModal, PermissionsModal.
- **Menus**: IdentityMenuContributor.

## Patterns Used

- **SufiComponentBase** — `L`, `Message`, `Notify`, `ExecuteWithLoadingAsync`, `CurrentUser` / `CurrentTenant`.  
- **Lazy services** — `IIdentityUserAppService`, `IIdentityRoleAppService` via `LazyGetRequiredService`.  
- **Loading keys** — Separate keys for load-users, load-roles, delete-user; `IsOperationLoading` on **SbDataGrid**.  
- **Permissions** — `[Authorize(Policy = IdentityPermissions.Users.Default)]` on pages; **AuthorizeView** for create/edit/delete actions.
- **User create/edit** — dedicated `UserCreate` and `UserEdit` pages.
- **Role and organization-unit create/edit** — **SbDialog** modals.
- **CRUD** — List with **SbDataGrid**, **SbTextField** filter, paging; delete with **Message.ConfirmAsync**.

## Dependencies

- **SufiChain.SufiPlatform.UI.Blazor**, **SufiChain.SufiPlatform.Identity.Application.Contracts**, **SufiChain.SufiPlatform.Permissions.Application.Contracts**.

Use Identity as a template for structure, menu contribution, permission checks, and CRUD + modal patterns.
