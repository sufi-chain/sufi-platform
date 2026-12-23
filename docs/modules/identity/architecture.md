# Identity Architecture

The Identity module wraps and extends ABP identity capabilities.

## Projects

- `Domain.Shared`
- `Domain`
- `Application.Contracts`
- `Application`
- `HttpApi`
- `HttpApi.Client`
- `Blazor`
- `Blazor.Public`
- `AspNetCore`
- `EntityFrameworkCore`
- `MongoDB`
- `Permissions.Domain.Identity`

## Important implementation notes

- the permission group name is `SufiIdentity`
- Application references Identity domain services
- Blazor references permission-management contracts for integrated permission workflows
