# SufiCom Architecture

Source folder: `modules/com`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.SufiCom.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.AspNetCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Blazor.Public` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Blazor.Server` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Blazor.WebAssembly` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Channels` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Channels.Email` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Channels.Telegram` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Server` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Webassembly` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Bot.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Bot.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Bot.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Bot.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Bot.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Chat.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Providers.Sms.IdehPardazan` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Providers.Sms.Kavenegar` | Project in this module |
| `SufiChain.SufiPlatform.SufiCom.Providers.Voice.Kavenegar` | Project in this module |

## Aggregates

- `BotChannelBinding`
- `BotDefinition`
- `BotIntakeFlow`
- `BotSessionState`
- `Channel`
- `ChannelMessageAudit`
- `ChatAiUsageReservation`
- `ChatMessage`
- `ChatQuestionCard`
- `ChatSession`
- `ConversationLink`
- `InboxNotification`
- `MessageTemplate`
- `OperatorQueue`
- `TelegramBotConnection`
- `TelegramConnection`
- `TelegramConnectionRateLimit`

## Module classes

- `SufiComApplicationContractsModule`
- `SufiComApplicationModule`
- `SufiComAspNetCoreModule`
- `SufiComBlazorModule`
- `SufiComBlazorPublicModule`
- `SufiComBlazorServerModule`
- `SufiComBlazorWebAssemblyModule`
- `SufiComChannelsEmailModule`
- `SufiComChannelsModule`
- `SufiComChannelsTelegramBotHttpApiModule`
- `SufiComChannelsTelegramBotModule`
- `SufiComChannelsTelegramModule`
- `SufiComChatApplicationContractsModule`
- `SufiComChatApplicationModule`
- `SufiComChatBlazorModule`
- `SufiComChatBlazorPublicModule`
- `SufiComChatBlazorServerModule`
- `SufiComChatBlazorWebAssemblyModule`
- `SufiComChatBotApplicationContractsModule`
- `SufiComChatBotApplicationModule`
- `SufiComChatBotBlazorModule`
- `SufiComChatBotDomainModule`
- `SufiComChatBotDomainSharedModule`
- `SufiComChatBotEntityFrameworkCoreModule`
- `SufiComChatBotHttpApiClientModule`
- `SufiComChatBotHttpApiModule`
- `SufiComChatBotMongoDbModule`
- `SufiComChatDomainModule`
- `SufiComChatDomainSharedModule`
- `SufiComChatEntityFrameworkCoreModule`
- `SufiComChatHttpApiClientModule`
- `SufiComChatHttpApiModule`
- `SufiComChatMongoDbModule`
- `SufiComDomainModule`
- `SufiComDomainSharedModule`
- `SufiComEntityFrameworkCoreModule`
- `SufiComForeignHostContractsModule`
- `SufiComForeignHostGatewayModule`
- `SufiComHmacModule`
- `SufiComHttpApiClientModule`
- `SufiComHttpApiModule`
- `SufiComMongoDbModule`
- `SufiComProvidersSmsIdehPardazanModule`
- `SufiComProvidersSmsKavenegarModule`
- `SufiComProvidersVoiceKavenegarModule`