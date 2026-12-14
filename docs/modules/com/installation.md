# SufiCom Installation

CLI module id: `com`.

CLI feature dependencies: users.

## Module classes

Depend on the module class that matches the host layer you are composing:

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

Add one persistence module when [Architecture](architecture.md) lists both EF Core and MongoDB. Do not add both for the same database.

Generated solutions select modules through `sufi new`. Exclude a catalog module with `--exclude-modules` when you do not want it in that solution.