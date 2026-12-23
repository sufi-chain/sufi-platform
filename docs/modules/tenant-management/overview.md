# Tenant Management Overview

The Tenant Management module stores tenants for a Sufi Platform host that enables ABP multi-tenancy. Open-source hosts keep that switch off. Inspect this module when a hosted Sufi Cloud or custom Enterprise solution needs host-side tenant operations, tenant-aware settings, or tenant-scoped feature control.

## What it enables

- tenant administration
- host-level tenant operations
- feature and settings integration in tenant workflows
- tenant-aware platform management

## How it fits the platform

Tenant Management stores tenants for a host that enables ABP multi-tenancy. Open-source templates leave that switch off and do not show tenant administration. Multi-tenant onboarding is available through hosted Sufi Cloud SaaS or a custom Enterprise license at [sufichain.com](https://sufichain.com). The module collaborates with Feature Management and Setting Management when a host turns tenancy on.

## Where to start in source

Open these packages first:

- `SufiChain.SufiPlatform.Tenants.Blazor` for the main management UI
- `SufiChain.SufiPlatform.Tenants.Application` and `.Application.Contracts` for tenant workflows and contracts
- `SufiChain.SufiPlatform.Tenants.Domain` for tenant-specific domain behavior
- `SufiChain.SufiPlatform.Tenants.HttpApi` for the remote management surface
