# Authentication

Modular auth for different hosting and identity scenarios in the Sufi Platform foundation of Sufi.

## Packages

| Package | Use case |
|---------|----------|
| **SufiChain.SufiPlatform.AspNetCore.Authentication.Abstractions** | Shared options; dependency of others |
| **SufiChain.SufiPlatform.AspNetCore.Authentication.Server** | Cookie login and logout through `SufiAccountController` |
| **SufiChain.SufiPlatform.AspNetCore.Authentication.WebAssembly** | WASM client (`SufiAccessTokenProvider`, auth handler) |
| **SufiChain.SufiPlatform.AspNetCore.Authentication.OpenIdConnect** | OIDC / external IdP |

## Features

- **Tiered**: Blazor calls API with Bearer tokens; Server module handles login/logout and token issuance.  
- **Single**: Auth typically cookie-based in the same process.  
- **WASM**: Token storage (e.g. localStorage), `SufiAccessTokenProvider`, optional auth callback page.  
- **OIDC**: Authority, client id/secret, scopes; standard OIDC flows.

## Integration

- Use **SufiBlazorClientHttpMessageHandler** (or equivalent) to attach tokens to HTTP calls when tiered.  
- Use **AuthorizeView** and **`[Authorize]`** for protected UI.  
- ABP Identity can back user validation and token creation; auth modules bridge Sufi Platform UI and ABP.
