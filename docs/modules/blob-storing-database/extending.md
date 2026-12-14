# Blob Storing Database Extending

Extend this module from the host or from another module.

- Depend on the module class for the layer you are extending. The class names are in [Installation](installation.md).
- Replace a registered service with `context.Services.Replace` when you must change a framework or module service.
- Add permissions in your own permission definition provider. Do not copy this module's permission group into another module.
- Keep new domain rules in your module. Do not add product rules to the host project.

The CLI catalog does not require another first-party module for this id.