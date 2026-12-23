# Extending Short Link Generator

- Depend on the short-links module class for the layer you are extending. The class names are in [Installation](installation.md).
- Create and manage links through `IShortUrlAppService`.
- Public redirects go through `ShortUrlRedirectController` and `IShortUrlPublicRedirector`.
- Replace a registered service with `context.Services.Replace` when you must change code generation, cache, or redirect behavior.
- Add permissions in your own permission definition provider. Do not copy the `SufiShortLinks` group into another module.

Short Links is a foundation module. `sufi new` includes it and does not let you exclude it.
