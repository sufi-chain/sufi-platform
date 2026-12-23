# Audit Logging Architecture

The module follows the standard administrative module shape:

- `Application.Contracts`
- `Application`
- `Domain`
- `Domain.Shared`
- `HttpApi`
- `HttpApi.Client`
- `Blazor`
- `EntityFrameworkCore`
- `MongoDB`

It wraps audit-log related contracts and presents them through a platform-aligned UI.
