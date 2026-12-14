# Roadmap

Product roadmap for Sufi Platform. Canonical short form also lives in the repository [README](../README.md#roadmap).

**Current position:** `0.1.0-beta.14.0.0` is the release line documented here. Foundation modules and the product modules below are in this repository under AGPL-3.0-only.

| Phase | Focus | Status |
| --- | --- | --- |
| 1 | Foundation (identity, tenants, audit, jobs, settings, SufiBlazor, SufiTheme, files, calendar, AI, tags, menus) | In this repository |
| 2 | Product modules (SufiCom, HelpDesk, AI Hooshvares, CRM, CMS, Forms, Branding, Dashboard) | In this repository |
| 3 | Finance (payments, wallets, invoicing, exchange rates) | In this repository |
| 4 | Commerce (subscriptions, booking, events) | Planned |
| 5 | ERP (workflows, approvals, procurement, projects, documents) | Planned |
| 6 | HR (employees, attendance, leave, payroll, org structure) | Planned |
| 7 | Scale (microservice boundaries and custom enterprise apps) | Planned |

## Scope notes

| Phase | Where it lives | Detail |
| --- | --- | --- |
| 1 | `sufi-platform/` | Identity, tenancy storage, editions, permissions, features, settings, localization, OpenIddict, audit, jobs, SufiBlazor, SufiTheme, File Manager, Calendar (including the assistant), AI workspaces, tags, menus, short links, blob database |
| 2 | `sufi-platform/modules/` | SufiCom (chat, channels, providers), HelpDesk, AI Hooshvares, CRM, CMS, Forms, Branding, Dashboard |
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
