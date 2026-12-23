# Extending Localization Management

- Depend on the localization module class for the layer you are extending.
- Add or replace texts through `ILocalizationTextAppService` and resources through `ILocalizationResourceAppService`.
- Contribute business-text editing through `IBusinessLocalizationEditorAppService` when a product needs that editor.
- Replace a registered service with `context.Services.Replace` when you must change cache or store behavior.
- Add permissions in your own permission definition provider. Do not copy the `SufiLocalization` group into another module.
