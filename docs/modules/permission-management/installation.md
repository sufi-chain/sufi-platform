# Permission Management Installation

## Main packages

- `SufiChain.SufiPlatform.Permissions.Application.Contracts`
- `SufiChain.SufiPlatform.Permissions.Application`
- `SufiChain.SufiPlatform.Permissions.Domain`
- `SufiChain.SufiPlatform.Permissions.Domain.Shared`
- `SufiChain.SufiPlatform.Permissions.HttpApi`
- `SufiChain.SufiPlatform.Permissions.HttpApi.Client`
- `SufiChain.SufiPlatform.Permissions.EntityFrameworkCore`
- `SufiChain.SufiPlatform.Permissions.MongoDB`

## Notable dependency pattern

Other modules, such as Identity, can reference permission-management contracts to embed permission assignment workflows into their own UI.
