# Sufi Platform

![Sufi Platform](docs/assets/sufi-platform-baner.png)

[![GitHub release](https://img.shields.io/github/v/release/sufi-chain/sufi-platform?include_prereleases&sort=semver)](https://github.com/sufi-chain/sufi-platform/releases/latest)
[![License: AGPL-3.0-only](https://img.shields.io/badge/license-AGPL--3.0--only-blue)](LICENSE)
[![GitHub stars](https://img.shields.io/github/stars/sufi-chain/sufi-platform)](https://github.com/sufi-chain/sufi-platform/stargazers)
[![SufiChain.SufiPlatform.Core](https://img.shields.io/nuget/vpre/SufiChain.SufiPlatform.Core?label=SufiChain.SufiPlatform.Core)](https://www.nuget.org/packages/SufiChain.SufiPlatform.Core)
[![SufiChain.SufiPlatform.CLI](https://img.shields.io/nuget/vpre/SufiChain.SufiPlatform.CLI?label=SufiChain.SufiPlatform.CLI)](https://www.nuget.org/packages/SufiChain.SufiPlatform.CLI)
[![SufiChain.SufiTheme](https://img.shields.io/nuget/vpre/SufiChain.SufiTheme?label=SufiChain.SufiTheme)](https://www.nuget.org/packages/SufiChain.SufiTheme)

**Modular Blazor platform for one organization.**

Sufi Platform is an application platform on [.NET 10](https://dotnet.microsoft.com/) and [ABP Framework](https://abp.io) 10.6.1. It is not an ABP fork. ABP supplies modularity, permissions, settings, auditing, and persistence through `Volo.Abp.*` packages. This repository adds the Sufi application layer: framework packages, SufiTheme, 28 modules, the `sufi` CLI, and the application template.

The UI stack is [SufiBlazor](https://github.com/sufi-chain/sufi-blazor) (`Sb*` components, MIT, separate repository) and SufiTheme (the shell in this repository). Generated applications run as one organization. Multi-tenant onboarding is hosted at [sufichain.com](https://sufichain.com).

## What is in this repository

| Path | Contents |
| --- | --- |
| `framework/` | `SufiChain.SufiPlatform.*` packages and five `SufiChain.SufiTheme.*` packages |
| `modules/` | 28 modules |
| `templates/app` | The solution the CLI generates. Generated files are MIT |
| `docs/` | Product and module documentation |

Framework areas:

| Area | Packages |
| --- | --- |
| Application base | Core, Ddd.Application, Ddd.Application.Contracts |
| UI | UI.Abstractions, UI.Domain.Shared, UI.Services, UI.Blazor, UI.Blazor.Server, UI.Blazor.WebAssembly |
| HTTP and auth | AspNetCore, AspNetCore.Mvc, Authentication.Abstractions, Authentication.OpenIdConnect, Authentication.Server, Authentication.WebAssembly, Authorization |
| AI | SufiAI, SufiAI.Abstractions, SufiAI.Hooshvare.Abstractions |
| Communications | SufiCom, SufiCom.Abstractions |
| Other | Captcha, Captcha.Recaptcha, Captcha.Turnstile, BlobStoring.S3Provider, Data, Features, Validation, TextTemplating, TextTemplating.Scriban, Content.Rendering, EventBus.Abstractions, FileManager.Abstractions, Tags.Abstractions, CLI, CLI.Core |
| Shell | SufiTheme, SufiTheme.Blazor, SufiTheme.Blazor.Server, SufiTheme.Blazor.WebAssembly, SufiTheme.Blazor.WebAssembly.Bundling |

Theme docs: [docs/framework/theme/README.md](docs/framework/theme/README.md).

## Modules

Full modules include EF Core and MongoDB projects. Branding and Dashboard ship application and Blazor projects. Blob Storing Database and OpenIddict are infrastructure modules.

| Module | Folder | What it does |
| --- | --- | --- |
| Account | `account` | Registration, sign-in, profile, password, two-factor authentication, OTP |
| Identity | `identity` | Users, roles, organization units, security logs |
| Permissions | `permissions` | Permission grants |
| Features | `features` | Feature values |
| Settings | `settings` | Setting groups and administration |
| Tenants | `tenants` | Tenant storage. Open-source hosts leave tenant administration off |
| Editions | `editions` | Named plans and the feature values bound to each plan |
| Audit Logging | `audit-logging` | Requests, actions, entity changes |
| Background Jobs | `jobs` | Job store, monitoring, retry |
| Localization | `localization` | Localization texts |
| OpenIddict | `openiddict` | OAuth and OpenID Connect stores for a tiered host |
| Users | `users` | User lookup and selectors |
| File Manager | `file-manager` | Files, folders, and storage providers |
| Blob Database | `blob-database` | Database blob provider |
| AI | `ai` | Experimental. Workspaces, RAG, MCP, usage. Not part of SufiOSS |
| AI Hooshvare | `ai-hooshvare` | Experimental. Hooshvare definitions and management. Not part of SufiOSS |
| Calendar | `calendar` | Calendars, events, availability, and the Calendar assistant (`SufiCalendar.Assistant`) |
| Menus | `menus` | Menus and the public menu API |
| Tags | `tags` | Tags and tag links |
| Short Links | `short-links` | Short URLs and click counts |
| SufiCom | `com` | Email, SMS, voice, inbox, chat, chat bot, channels, and providers |
| CMS | `cms` | Pages, publishing, and the public site |
| CRM | `crm` | Contacts |
| Forms | `forms` | Form design, publishing, and submissions |
| HelpDesk | `helpdesk` | Knowledge base, tickets, and live chat |
| Finance | `finance` | Payments, wallets, invoicing, exchange rates, and payment providers |
| Branding | `branding` | Application name, logos, and colors |
| Dashboard | `dashboard` | Home page at `/panel/dashboard` |

Catalog: [docs/modules/index.md](docs/modules/index.md).

`sufi new --list-modules` prints every registry key. Foundation modules stay included and cannot be excluded: `identity`, `account`, `permissions`, `features`, `settings`, `tenants`, `file-manager`, `audit-logging`, `jobs`, `localization`, `ai`, `com-providers`, `short-links`, `blob-database`, `users`, `openiddict`, `sufi-theme`, `calendar`, `menus`, `tags`. Default optional modules are `ai-hooshvare`, `branding`, `cms`, `com`, `crm`, `dashboard`, `editions`, `finance`, `forms`, and `helpdesk`. `file-manager-demo` is optional and is not installed unless you request it.

## Create an application

Requirements: .NET 10 SDK. Docker when you want PostgreSQL, SQL Server, MySQL, MariaDB, or MongoDB in a container. SQLite needs no extra server.

```bash
dotnet tool install -g SufiChain.SufiPlatform.CLI
sufi new MyCompany.MyProduct --solution-kind webapp --database ef --ef-provider sqlite --no-interactive
```

`--database` is `ef` or `mongo` (default `mongo`). `--solution-kind` is `webapp` or `layered`. `--ef-provider` is `sqlserver`, `postgresql`, `mysql`, `mariadb`, or `sqlite`. Add modules with `--modules` and remove default modules with `--exclude-modules`. `sufi new` with no name starts the wizard. `sufi new` does not ask for a login and does not write a licence file.

```bash
cd MyCompany.MyProduct/src/MyCompany.MyProduct.DbMigrator
dotnet run
cd ../MyCompany.MyProduct.Blazor.WebApp
dotnet run
```

Open `https://localhost:44338`. Sign in as `admin`. The seeded password is the Identity default. Change it before the host is reachable outside your machine.

A tiered solution uses separate HttpApi and AuthServer hosts:

```bash
sufi new MyCompany.MyProduct --solution-kind layered --tiered --database ef --ef-provider postgresql --no-interactive
```

Run the same product without generating a solution: [sufi-platform-oss](https://github.com/sufi-chain/sufi-platform-oss) (`docker compose` in `etc/docker`, then http://localhost:8080).

## License

Framework, modules, and SufiTheme in this repository are [AGPL-3.0-only](LICENSE).

Files created by `sufi new` from `templates/app` are MIT. SufiBlazor is MIT.

## Build and test

```bash
dotnet restore SufiChain.SufiPlatform.slnx
dotnet build SufiChain.SufiPlatform.slnx -c Release
dotnet test SufiChain.SufiPlatform.slnx -c Release
```

Contributor notes, including version pins and public CI, are in [CONTRIBUTING.md](CONTRIBUTING.md).

## Documentation

- [Start here](docs/index.md)
- [Installation](docs/installation.md)
- [CLI](docs/framework/cli.md)
- [Module catalog](docs/modules/index.md)
- [SufiTheme](docs/framework/theme/README.md)

## Project

- Website: https://sufichain.com
- Issues: https://github.com/sufi-chain/sufi-platform/issues
- SufiBlazor: https://github.com/sufi-chain/sufi-blazor
