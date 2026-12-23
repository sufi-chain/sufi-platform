# Multi-Tenancy

Open-source hosts and `sufi new` keep multi-tenancy **off** (`AbpMultiTenancyOptions.IsEnabled = false`). They do not create tenants, switch tenants, or show a tenant-management menu. Multi-tenant onboarding is available through hosted Sufi Cloud SaaS or a custom Enterprise license at [sufichain.com](https://sufichain.com).

Reusable modules still implement `IMultiTenant`, `CurrentTenant`, data filters, and `TenantId` columns. A commercial or Enterprise host can enable those primitives in its own solution.

Tenant resolution via a **middleware** and a **resolver chain**. First resolver to return a tenant wins.

## Built-in Resolvers (by priority)

ABP configures these resolvers by default. `CurrentUser` is first for security. The default parameter, header, route, and cookie name is `__tenant`.

| Resolver | Source | Typical use |
|----------|--------|-------------|
| **CurrentUser** | Claims of the signed-in user | Always first |
| **QueryString** | `?__tenant=...` | Links, redirects |
| **Route** | `__tenant` route value | Multi-tenant routes |
| **Header** | `__tenant` HTTP header | APIs, SPA |
| **Cookie** | `__tenant` cookie | Web apps |

Domain and subdomain resolution is optional. Add it with `AddDomainTenantResolver` when the host should resolve `tenant.example.com`.

## Features

- **Custom resolvers**: Inherit `TenantResolveContributorBase` or implement `ITenantResolveContributor` (`Name`, `ResolveAsync`). Set `context.TenantIdOrName` when the contributor can resolve a tenant. Add the contributor to `AbpTenantResolveOptions.TenantResolvers`.  
- **CurrentTenant**: Access via `ICurrentTenant` / SufiComponentBase `CurrentTenant` (Id, Name, IsAvailable).  
- **Data filtering**: Use ABP’s multi-tenant filtering; disable when needed for host-only operations.

## Configuration

Configure each resolver (enabled, header name, cookie name, etc.) through options. Middleware runs after auth, before app logic.
