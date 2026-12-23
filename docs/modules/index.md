# Module Catalog

This catalog describes the module folders under `modules/` in Sufi Platform `0.1.0-beta.15.1.0`. ABP packages are `10.6.1`.

v0.1.0 production modules are Calendar, CMS, Com, CRM, File Manager, Finance, Forms, HelpDesk, Short Links, Tags, and Menus. AI and AI Hooshvare are experimental. They are not part of SufiOSS.

Each module page set is `index`, `overview`, `features`, `installation`, `configuration`, `usage`, `architecture`, `permissions`, `settings`, `extending`, and `api`.

## Administration and platform modules

| Module | Source folder | Responsibility | Docs |
| --- | --- | --- | --- |
| Account | `account` | Sign-in, registration, profile, password, 2FA/OTP | [Account](account/index.md) |
| Audit Logging | `audit-logging` | Requests, actions, exceptions, entity changes | [Audit Logging](audit-logging/index.md) |
| Background Jobs | `jobs` | Job store, admin monitoring, retry | [Background Jobs](background-jobs/index.md) |
| Editions | `editions` | Named editions bound to feature policy values | [Editions](editions/index.md) |
| Feature Management | `features` | Feature definitions and values | [Feature Management](feature-management/index.md) |
| Identity | `identity` | Users, roles, organization units, security logs, dynamic claims | [Identity](identity/index.md) |
| Localization Management | `localization` | Localization resources and texts | [Localization Management](localization-management/index.md) |
| Permission Management | `permissions` | Permission grants and authorization store | [Permission Management](permission-management/index.md) |
| Setting Management | `settings` | Settings administration and groups | [Setting Management](setting-management/index.md) |
| Tenant Management | `tenants` | Tenant storage for hosts that enable ABP multi-tenancy | [Tenant Management](tenant-management/index.md) |

Open-source hosts keep tenant administration off. The tenants module stays in the tree so a hosted Sufi Cloud or custom Enterprise solution can enable ABP multi-tenancy.

## Business and experience modules

| Module | Source folder | Responsibility | Docs |
| --- | --- | --- | --- |
| AI | `ai` | Experimental. Not part of SufiOSS | [AI](ai/index.md) |
| AI Hooshvare | `ai-hooshvare` | Experimental. Not part of SufiOSS | [AI Hooshvare](ai-hooshvare/index.md) |
| Branding | `branding` | Application name, logos, and colors | [Branding](branding/index.md) |
| Calendar | `calendar` | Events, availability, assistant, MCP scheduling tools | [Calendar](calendar/index.md) |
| SufiCMS | `cms` | Pages, publishing, and public content delivery | [SufiCMS](cms/index.md) |
| SufiCom | `com` | Email, SMS, voice, chat, channels, and providers | [SufiCom](com/index.md) |
| SufiCRM | `crm` | Contacts and customer records | [SufiCRM](crm/index.md) |
| Dashboard | `dashboard` | Home page and module statistic widgets | [Dashboard](dashboard/index.md) |
| File Manager | `file-manager` | Files, media, uploads, folders | [File Manager](file-manager/index.md) |
| SufiFinance | `finance` | Payments, wallets, invoicing, exchange rates | [SufiFinance](finance/index.md) |
| SufiForms | `forms` | Form building, publishing, and submissions | [SufiForms](forms/index.md) |
| HelpDesk | `helpdesk` | Knowledge base, ticketing, and live chat | [HelpDesk](helpdesk/index.md) |
| Menu Management | `menus` | Dynamic menus and public menu API | [Menu Management](menu-management/index.md) |
| Short Link Generator | `short-links` | Short URLs, redirects, click analytics | [Short Link Generator](short-link-generator/index.md) |
| Tags Management | `tags` | Tags and tag-to-entity links | [Tags Management](tags-management/index.md) |
| Users | `users` | User lookup and public selectors | [Users](users/index.md) |

Branding and Dashboard ship application and Blazor projects. The other full modules also ship EF Core and MongoDB projects.

## Infrastructure modules

| Module | Source folder | Responsibility | Docs |
| --- | --- | --- | --- |
| Blob Storing Database | `blob-database` | Database-backed blob provider (EF Core and MongoDB) | [Blob Storing Database](blob-storing-database/index.md) |
| OpenIddict | `openiddict` | OAuth/OIDC server stores for tiered hosts | [OpenIddict](openiddict/index.md) |

## CLI module ids

`sufi new --list-modules` prints the full registry. Foundation keys stay included: `identity`, `account`, `permissions`, `features`, `settings`, `tenants`, `file-manager`, `audit-logging`, `jobs`, `localization`, `ai`, `com-providers`, `short-links`, `blob-database`, `users`, `openiddict`, `sufi-theme`, `calendar`, `menus`, `tags`. Default optional keys are `ai-hooshvare`, `branding`, `cms`, `com`, `crm`, `dashboard`, `editions`, `finance`, `forms`, and `helpdesk`. `file-manager-demo` is optional and is not installed unless requested.

The Calendar assistant is part of the Calendar module. Its feature name is `SufiCalendar.Assistant`.
