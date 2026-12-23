# Modules C4 Model

High-level views of the 28 module folders under `modules/`. Per-module detail lives under [Module Catalog](../modules/index.md).

## System context

```
┌──────────┐    ┌──────────────────────────────┐    ┌──────────────┐
│  End     │    │  Sufi Platform Modules        │    │  External    │
│  Users   │◄──►│  (28 modules)                │───►│  Services    │
└──────────┘    └──────────────────────────────┘    └──────────────┘
```

## Container diagram

```
┌─────────────────────────────────────────────────────────────────────┐
│                    Host Application                                  │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────────────┐ │
│  │ Blazor UI   │  │ REST API    │  │  Background Workers         │ │
│  │ (SignalR)   │  │ (Controllers)│  │  (Jobs, Events)             │ │
│  └─────────────┘  └─────────────┘  └─────────────────────────────┘ │
│                                                                      │
│  ┌─────────────────────────────────────────────────────────────────┐│
│  │                    Module Layer (28 modules)                     ││
│  │  Account · Identity · Calendar · SufiCom · CMS · Finance · …    ││
│  └─────────────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────────────┘
         │                   │                    │
    ┌────┴────┐        ┌─────┴─────┐       ┌────┴────┐
    │PostgreSQL│        │  MongoDB  │       │   S3    │
    └──────────┘        └───────────┘       └─────────┘
```

## Calendar module (example)

```
Calendar Module
├── Calendar.Domain — Event, Calendar, recurrence value objects
├── Calendar.Application — app services, MCP seed contributor
├── Calendar.AI — MCP tool implementations
├── Calendar.Blazor / Blazor.Public — admin + public scheduler UI
└── Calendar.EntityFrameworkCore / MongoDB
```

## AI module (example)

```
AI Module (SufiChain.SufiPlatform.SufiAI.*)
├── Domain — Workspace, AIModelConfiguration, MCPServer, DocumentChunk
├── Application — Workspace, RAG, MCP, usage app services
├── HttpApi — OpenAI-compatible `/v1` endpoints + dynamic API
├── Blazor — admin UI
└── EntityFrameworkCore / MongoDB — persistence; vectors via Qdrant or Pgvector
```

Prefer [AI Architecture](../modules/ai/architecture.md) and [Calendar](../modules/calendar/index.md) for current entity and package names.

## Related

- [Architecture decisions](decisions.md)
- [Framework C4](c4-framework.md)
- [Module Architecture](../framework/module-architecture.md)
