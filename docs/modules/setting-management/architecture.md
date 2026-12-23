# Setting Management Architecture

This module wraps ABP setting management and adds a composable Blazor UI.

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

## UI extension model

The Blazor project contains an `ISettingComponentContributor` abstraction and `SettingManagementComponentOptions`, allowing settings groups to be registered and ordered.
