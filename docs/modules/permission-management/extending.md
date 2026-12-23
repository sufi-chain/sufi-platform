# Extending Permission Management

- Depend on the permissions module class for the layer you are extending.
- Define new permissions in your own `PermissionDefinitionProvider`.
- Call `IPermissionAppService` from admin UI that needs grant editing.
- Replace a registered service with `context.Services.Replace` when you must change grant lookup or resource permission behavior.
