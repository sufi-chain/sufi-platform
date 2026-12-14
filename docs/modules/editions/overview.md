# Editions Overview

## Role

- **Edition** aggregate: `Name`, `DisplayName`, `Code`, `IsActive`
- Admin CRUD at `/panel/admin/editions`
- Entitlement resolution through `IEntitlementSource` with `FeatureCheckerEntitlementSource` at runtime
- `ILicenseApiEntitlementSource` exists as a contract for on-prem license confirmation (not implemented yet)

## Relationship to hosts

- A host can reference `EditionId` and seed feature values for a plan
- Editions has no hooshvare of its own

## CLI

The module key is `editions`. `ModuleRegistry` registers it with `IsDefault = true`.


## Related

- [Features](features.md)
- [Installation](installation.md)
- [Permissions](permissions.md)
