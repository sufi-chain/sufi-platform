---
title: SufiChain.SufiPlatform.SufiAI.Blazor.Host
type: project-readme
area: platform
status: active
source_path: "sufi-platform/modules/ai/host/SufiChain.SufiPlatform.SufiAI.Blazor.Host/SufiChain.SufiPlatform.SufiAI.Blazor.Host.csproj"
tags:
  - project
  - ai-kb
  - kb/area/platform
---

# SufiChain.SufiPlatform.SufiAI.Blazor.Host

This README describes the `SufiChain.SufiPlatform.SufiAI.Blazor.Host` project.
The project source is `sufi-platform/modules/ai/host/SufiChain.SufiPlatform.SufiAI.Blazor.Host/SufiChain.SufiPlatform.SufiAI.Blazor.Host.csproj`.

## Project metadata

| Field | Value |
| --- | --- |
| Project file | `sufi-platform/modules/ai/host/SufiChain.SufiPlatform.SufiAI.Blazor.Host/SufiChain.SufiPlatform.SufiAI.Blazor.Host.csproj` |
| Target framework(s) | `net10.0` |
| Project references | ../../../account/src/SufiChain.SufiPlatform.Account.Application/SufiChain.SufiPlatform.Account.Application.csproj,../../../account/src/SufiChain.SufiPlatform.Account.HttpApi/SufiChain.SufiPlatform.Account.HttpApi.csproj,../../../account/src/SufiChain.SufiPlatform.Account.Blazor/SufiChain.SufiPlatform.Account.Blazor.csproj,../../../identity/src/SufiChain.SufiPlatform.Identity.Application/SufiChain.SufiPlatform.Identity.Application.csproj,../../../identity/src/SufiChain.SufiPlatform.Identity.HttpApi/SufiChain.SufiPlatform.Identity.HttpApi.csproj,../../../identity/src/SufiChain.SufiPlatform.Identity.Blazor/SufiChain.SufiPlatform.Identity.Blazor.csproj,../../../identity/src/SufiChain.SufiPlatform.Identity.MongoDB/SufiChain.SufiPlatform.Identity.MongoDB.csproj,../../../identity/src/SufiChain.SufiPlatform.Permissions.Domain.Identity/SufiChain.SufiPlatform.Permissions.Domain.Identity.csproj,../../../tenants/src/SufiChain.SufiPlatform.Tenants.Application/SufiChain.SufiPlatform.Tenants.Application.csproj,../../../tenants/src/SufiChain.SufiPlatform.Tenants.HttpApi/SufiChain.SufiPlatform.Tenants.HttpApi.csproj,../../../tenants/src/SufiChain.SufiPlatform.Tenants.Blazor/SufiChain.SufiPlatform.Tenants.Blazor.csproj,../../../tenants/src/SufiChain.SufiPlatform.Tenants.MongoDB/SufiChain.SufiPlatform.Tenants.MongoDB.csproj,../../../permissions/src/SufiChain.SufiPlatform.Permissions.Application/SufiChain.SufiPlatform.Permissions.Application.csproj,../../../permissions/src/SufiChain.SufiPlatform.Permissions.HttpApi/SufiChain.SufiPlatform.Permissions.HttpApi.csproj,../../../permissions/src/SufiChain.SufiPlatform.Permissions.MongoDB/SufiChain.SufiPlatform.Permissions.MongoDB.csproj,../../../permissions/src/SufiChain.SufiPlatform.Permissions.Domain/SufiChain.SufiPlatform.Permissions.Domain.csproj,../../../features/src/SufiChain.SufiPlatform.Features.Application/SufiChain.SufiPlatform.Features.Application.csproj,../../../features/src/SufiChain.SufiPlatform.Features.HttpApi/SufiChain.SufiPlatform.Features.HttpApi.csproj,../../../features/src/SufiChain.SufiPlatform.Features.Blazor/SufiChain.SufiPlatform.Features.Blazor.csproj,../../../features/src/SufiChain.SufiPlatform.Features.MongoDB/SufiChain.SufiPlatform.Features.MongoDB.csproj,../../../settings/src/SufiChain.SufiPlatform.Settings.Application/SufiChain.SufiPlatform.Settings.Application.csproj,../../../settings/src/SufiChain.SufiPlatform.Settings.HttpApi/SufiChain.SufiPlatform.Settings.HttpApi.csproj,../../../settings/src/SufiChain.SufiPlatform.Settings.Blazor/SufiChain.SufiPlatform.Settings.Blazor.csproj,../../../settings/src/SufiChain.SufiPlatform.Settings.MongoDB/SufiChain.SufiPlatform.Settings.MongoDB.csproj,../../../audit-logging/src/SufiChain.SufiPlatform.AuditLogging.MongoDB/SufiChain.SufiPlatform.AuditLogging.MongoDB.csproj,../../../openiddict/src/SufiChain.SufiPlatform.OpenIddict.AspNetCore/SufiChain.SufiPlatform.OpenIddict.AspNetCore.csproj,../../../openiddict/src/SufiChain.SufiPlatform.OpenIddict.MongoDB/SufiChain.SufiPlatform.OpenIddict.MongoDB.csproj,../../src/SufiChain.SufiPlatform.SufiAI.Application/SufiChain.SufiPlatform.SufiAI.Application.csproj,../../src/SufiChain.SufiPlatform.SufiAI.HttpApi/SufiChain.SufiPlatform.SufiAI.HttpApi.csproj,../../src/SufiChain.SufiPlatform.SufiAI.Blazor/SufiChain.SufiPlatform.SufiAI.Blazor.csproj,../../src/SufiChain.SufiPlatform.SufiAI.MongoDB/SufiChain.SufiPlatform.SufiAI.MongoDB.csproj,../../src/SufiChain.SufiPlatform.SufiAI.Pgvector/SufiChain.SufiPlatform.SufiAI.Pgvector.csproj,../../src/SufiChain.SufiPlatform.SufiAI.Qdrant/SufiChain.SufiPlatform.SufiAI.Qdrant.csproj,../../src/SufiChain.SufiPlatform.SufiAI.Provider.AvalAI/SufiChain.SufiPlatform.SufiAI.Provider.AvalAI.csproj,../../src/SufiChain.SufiPlatform.SufiAI.Provider.HuggingFace/SufiChain.SufiPlatform.SufiAI.Provider.HuggingFace.csproj,../../src/SufiChain.SufiPlatform.SufiAI.Provider.Liara/SufiChain.SufiPlatform.SufiAI.Provider.Liara.csproj,../../src/SufiChain.SufiPlatform.SufiAI.Provider.OpenRouter/SufiChain.SufiPlatform.SufiAI.Provider.OpenRouter.csproj,../../../../framework/SufiChain.SufiTheme.Blazor/SufiChain.SufiTheme.Blazor.csproj,../../../../framework/SufiChain.SufiTheme.Blazor.Server/SufiChain.SufiTheme.Blazor.Server.csproj |

## Developer wiki

[Open the canonical developer wiki](../../../../documents/developer-wiki/SufiPlatform/Overview.md).

## Validation

Build and test status is **not verified** by this README. Follow the workspace validation rules before reporting a successful build or test.
