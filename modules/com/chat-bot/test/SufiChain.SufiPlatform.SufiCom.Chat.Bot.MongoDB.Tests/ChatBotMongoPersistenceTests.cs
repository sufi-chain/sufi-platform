using Mongo2Go;
using MongoDB.Driver;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.MongoDB;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class ChatBotMongoPersistenceTests : AbpIntegratedTest<ChatBotMongoTestModule>
{
    private static readonly Guid TenantA = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc3");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    [Fact]
    public async Task Flow_steps_rules_and_session_path_round_trip()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var bot = new BotDefinition(Guid.NewGuid(), TenantA, "Mongo bot", "mongo-bot");
                bot.Enable();
                await GetRequiredService<IBotDefinitionRepository>().InsertAsync(bot, autoSave: true);

                var flow = new BotIntakeFlow(Guid.NewGuid(), TenantA, bot.Id, 1);
                var topic = new BotIntakeStep(Guid.NewGuid(), "topic", BotIntakeStepType.QuestionCard, BotPresentation.Chat, "What do you need?", 0, true, "thanks");
                topic.AddOption(new BotIntakeStepOption(Guid.NewGuid(), 0, "billing", "Billing", "billing"));
                topic.AddBranchRule(new BotIntakeBranchRule(Guid.NewGuid(), 0, BotBranchConditionKind.OptionEquals, "billing", conditionValue: "billing"));
                flow.AddStep(topic);
                flow.AddStep(new BotIntakeStep(Guid.NewGuid(), "billing", BotIntakeStepType.Text, BotPresentation.Chat, "Account?", 1));
                flow.AddStep(new BotIntakeStep(Guid.NewGuid(), "thanks", BotIntakeStepType.Content, BotPresentation.Both, "Thanks", 2));
                flow.Publish();
                await GetRequiredService<IBotIntakeFlowRepository>().InsertAsync(flow, autoSave: true);

                var session = new BotSessionState(Guid.NewGuid(), TenantA, Guid.NewGuid(), bot.Id, flow.Id, flow.Version, BotChannelType.Api);
                session.EnterAwaiting(Guid.NewGuid(), "topic", DateTime.UtcNow);
                session.RecordAnswer(Guid.NewGuid(), "topic", null, "billing", false, Guid.NewGuid(), "billing", Guid.NewGuid(), true, DateTime.UtcNow);
                await GetRequiredService<IBotSessionStateRepository>().InsertAsync(session, autoSave: true);

                var loadedFlow = await GetRequiredService<IBotIntakeFlowRepository>().FindPublishedByBotAsync(bot.Id);
                loadedFlow.ShouldNotBeNull();
                loadedFlow!.PublishedAt.ShouldNotBeNull();
                loadedFlow.Steps.Count.ShouldBe(3);
                loadedFlow.FindStep("topic")!.BranchRules.Single().NextStepKey.ShouldBe("billing");

                var loadedSession = await GetRequiredService<IBotSessionStateRepository>().FindByChatSessionIdAsync(session.ChatSessionId);
                loadedSession.ShouldNotBeNull();
                loadedSession!.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);
                loadedSession.CurrentStepKey.ShouldBe("billing");
                loadedSession.Path.Count.ShouldBe(2);
                loadedSession.Answers.Single().SelectedOptionValue.ShouldBe("billing");
            }
        });
    }

    [Fact]
    public async Task Question_card_round_trips_in_mongo()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var messageId = Guid.NewGuid();
                var card = new ChatQuestionCard(Guid.NewGuid(), TenantA, messageId, Guid.NewGuid(), "Pick one", false);
                card.AddReply(new ChatQuestionCardReply(Guid.NewGuid(), 0, "yes", "Yes"));
                card.RecordAnswer("yes", null, DateTime.UtcNow);
                await GetRequiredService<IChatQuestionCardRepository>().InsertAsync(card, autoSave: true);

                var loaded = await GetRequiredService<IChatQuestionCardRepository>().FindByMessageIdAsync(messageId);
                loaded.ShouldNotBeNull();
                loaded!.AnswerText.ShouldBe("Yes");
                loaded.Replies.Single().Value.ShouldBe("yes");
            }
        });
    }

    private async Task WithUnitOfWorkAsync(Func<Task> action)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        await action();
        await uow.CompleteAsync();
    }
}

public static class ChatBotMongoRunner
{
    private static readonly Lazy<MongoDbRunner> Runner = new(() =>
    {
        var runner = MongoDbRunner.Start();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => runner.Dispose();
        return runner;
    });

    public static string ConnectionString { get; } = new MongoUrlBuilder(Runner.Value.ConnectionString)
    {
        DatabaseName = "ChatBotModelV2Tests"
    }.ToString();
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(SufiComChatBotMongoDbModule),
    typeof(SufiComChatMongoDbModule))]
public class ChatBotMongoTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var connectionString = ChatBotMongoRunner.ConnectionString;
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connectionString;
            options.ConnectionStrings[ChatBotDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[ChatDbProperties.ConnectionStringName] = connectionString;
        });
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
    }
}
