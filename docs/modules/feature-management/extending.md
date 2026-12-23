# Extending Feature Management

- Define product features in your own `FeatureDefinitionProvider`.
- Open `FeaturesModal` from the host or tenant screen that needs feature editing.
- Check features with the ABP feature checker or the Sufi feature helpers.
- Add permissions in your own permission definition provider. Do not copy the `SufiFeatures` group into another module.
