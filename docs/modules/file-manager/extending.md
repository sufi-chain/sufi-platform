# Extending File Manager

Extend File Manager from the host or from another module.

- Depend on the module class for the layer you are extending. The class names are in [Installation](installation.md).
- Define upload rules with `FileManagerOptions.DefineStructure` and pass that structure key on upload. See [Integration Guide](integration-guide.md).
- Replace a registered service with `context.Services.Replace` when you must change storage or processing behavior.
- Add permissions in your own permission definition provider. Do not copy the `SufiFileManager` permission group into another module.
- Keep new domain rules in your module. Do not add product rules to the host project.

File Manager is a foundation module. `sufi new` includes it and does not let you exclude it.
