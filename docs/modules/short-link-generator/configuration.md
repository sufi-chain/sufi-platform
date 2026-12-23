# Short Link Generator Configuration

The module defines a settings surface for URL generation and redirect behavior.

## Defined settings

| Setting | Purpose |
| --- | --- |
| `SufiShortLinks.BaseUrl` | Base URL used when generating full short URLs |
| `SufiShortLinks.ShortUrl.RedirectRoute` | Route prefix used for redirect endpoints |
| `SufiShortLinks.ShortUrl.ShortCodeLength` | Generated short-code length |
| `SufiShortLinks.ShortUrl.CacheExpirationMinutes` | Cache duration for short-link resolution |
| `SufiShortLinks.ShortUrl.DefaultExpirationDays` | Default expiration window for generated links |

Set `SufiShortLinks.BaseUrl` to the public host URL in each environment. Redirects use the configured route prefix. Lookups use the cache expiration setting.
