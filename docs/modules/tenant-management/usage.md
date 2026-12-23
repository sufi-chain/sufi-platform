# Tenant Management Usage

Open-source hosts leave multi-tenancy off and do not show tenant administration. The workflows below apply when a hosted Sufi Cloud or custom Enterprise solution enables ABP multi-tenancy.

## Typical host-administrator workflows

- browse tenants
- create and update tenant records
- switch to tenant-oriented operational tasks
- review tenant-specific settings and feature-related behavior
- use tenant-lookup and tenant-selector experiences where needed

## UI and service highlights

The public source includes:

- `Tenants` page at `/panel/admin/tenant-management/tenants`
- `TenantSettings` page at `/panel/admin/tenant-management/tenants/{TenantId:guid}/settings`
- tenant-related menu integration
- `ITenantLookupAppService` for selector-style experiences

## Why it matters

Tenant storage stays in this module so a host that enables multi-tenancy can administer tenants without replacing the platform identity and settings stack.
