# Feature Management Architecture

This module wraps ABP feature management and adds the Sufi permission group `SufiFeatures`.

## Projects

- `Application.Contracts`
- `Application`
- `Domain`
- `Domain.Shared`
- `HttpApi`
- `HttpApi.Client`
- `Blazor`
- `EntityFrameworkCore`
- `MongoDB`

The Blazor project does not declare a `@page` route. It ships `FeaturesModal` for host and tenant feature editing.
