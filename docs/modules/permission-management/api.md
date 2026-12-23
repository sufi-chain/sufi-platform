# Permission Management API

## Application service contracts

- `IPermissionAppService`

`GetAsync` and `GetByGroupAsync` read grants for a provider name and key. `UpdateAsync` writes those grants. Resource methods read and write resource permission grants and return resource permission definitions.

## HTTP

HttpApi and HttpApi.Client expose `IPermissionAppService` through the standard ABP dynamic API.
