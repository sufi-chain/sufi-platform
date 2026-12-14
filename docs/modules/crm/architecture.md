# SufiCRM Architecture

Source folder: `modules/crm`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.SufiCRM.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Contacts.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Contacts.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Contacts.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Contacts.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Contacts.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Contacts.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Contacts.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Contacts.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Contacts.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiCRM.MongoDB` | Project in this module |

## Aggregates

- `Activity`
- `Company`
- `Contact`
- `ContactCompanyLink`
- `Deal`
- `Pipeline`
- `Stage`

## Module classes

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