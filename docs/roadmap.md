# Roadmap

Product roadmap for Sufi Platform. The module catalog is in [README](../README.md) and [Module Catalog](modules/index.md).

**Current position:** `0.1.0-beta.15.1.0`. v0.1.0 production modules are Calendar, CMS, Com, CRM, File Manager, Finance, Forms, HelpDesk, Short Links, Tags, and Menus. AI and Hooshvare stay in this repository as experimental modules and are not part of SufiOSS.

| Phase | Focus | Status |
| --- | --- | --- |
| 1 | Foundation (identity, tenants, audit, jobs, settings, SufiBlazor, SufiTheme, files, calendar, tags, menus, short links) | In this repository. AI stays experimental |
| 2 | Production modules (SufiCom, HelpDesk, CRM, CMS, Forms, Finance, Branding, Dashboard) | In this repository. Hooshvare stays experimental |
| 3 | Finance (payments, wallets, invoicing, exchange rates) | In this repository |
| 4 | Commerce (subscriptions, booking, events) | Planned |
| 5 | ERP (workflows, approvals, procurement, projects, documents) | Planned |
| 6 | HR (employees, attendance, leave, payroll, org structure) | Planned |
| 7 | Scale (microservice boundaries and custom enterprise apps) | Planned |

## Scope notes

| Phase | Where it lives | Detail |
| --- | --- | --- |
| 1 | `sufi-platform/` | Identity, tenancy storage, editions, permissions, features, settings, localization, OpenIddict, audit, jobs, SufiBlazor, SufiTheme, File Manager, Calendar (including the assistant), experimental AI workspaces, tags, menus, short links, blob database |
| 2 | `sufi-platform/modules/` | SufiCom, HelpDesk, CRM, CMS, Forms, Branding, Dashboard. Hooshvare stays experimental |
| 3 | `sufi-platform/modules/finance/` | Payments, wallets, invoicing, exchange rates, and payment provider projects |
| 4 | Planned | Subscriptions, services, booking, events |
| 5 | Planned | Workflows, approvals, procurement, projects, documents |
| 6 | Planned | Employees, attendance, leave, payroll, org structure |
| 7 | Planned | Microservice boundaries and custom enterprise apps on the same core |

## How to propose items

Describe the user problem, expected outcome, affected modules, and whether the need is reusable or product-specific. See [Product Creation Guide](product-creation-guide.md) and [Product Overview](product-overview.md).

## Notes

- Prefer product language over implementation detail.
- Phases 1–3 are source in this repository under AGPL-3.0-only. Open-source hosts run as one organization. Multi-tenant onboarding is available through hosted Sufi Cloud SaaS or a custom Enterprise license at [sufichain.com](https://sufichain.com).
- Link a shipped module to its page in the [Module Catalog](modules/index.md).
- Commerce, ERP, and HR stay planned until source for those phases exists in this repository.
