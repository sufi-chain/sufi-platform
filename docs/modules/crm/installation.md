# SufiCRM Installation

CLI module id: `crm`.

CLI feature dependencies: tags.

## Module classes

Depend on the module class that matches the host layer you are composing:

- `SufiCRMApplicationContractsModule`
- `SufiCRMApplicationModule`
- `SufiCRMBlazorModule`
- `SufiCRMContactsApplicationContractsModule`
- `SufiCRMContactsApplicationModule`
- `SufiCRMContactsBlazorModule`
- `SufiCRMContactsDomainModule`
- `SufiCRMContactsDomainSharedModule`
- `SufiCRMContactsEntityFrameworkCoreModule`
- `SufiCRMContactsHttpApiClientModule`
- `SufiCRMContactsHttpApiModule`
- `SufiCRMContactsMongoDbModule`
- `SufiCRMDomainModule`
- `SufiCRMDomainSharedModule`
- `SufiCRMEntityFrameworkCoreModule`
- `SufiCRMHttpApiClientModule`
- `SufiCRMHttpApiModule`
- `SufiCRMMongoDbModule`

Add one persistence module when [Architecture](architecture.md) lists both EF Core and MongoDB. Do not add both for the same database.

Generated solutions select modules through `sufi new`. Exclude a catalog module with `--exclude-modules` when you do not want it in that solution.