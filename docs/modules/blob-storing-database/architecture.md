# Blob Storing Database Architecture

Source folder: `modules/blob-database`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.BlobDatabase.Domain` | Project in this module |
| `SufiChain.SufiPlatform.BlobDatabase.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.BlobDatabase.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.BlobDatabase.MongoDB` | Project in this module |

## Aggregates

- `DatabaseBlob`
- `DatabaseBlobContainer`

## Module classes

- `SufiBlobDatabaseDomainModule`
- `SufiBlobDatabaseDomainSharedModule`
- `SufiBlobDatabaseEntityFrameworkCoreModule`
- `SufiBlobDatabaseMongoDbModule`