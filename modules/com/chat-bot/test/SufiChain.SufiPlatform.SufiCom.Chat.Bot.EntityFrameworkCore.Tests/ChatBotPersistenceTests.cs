using System.Security.Claims;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Features;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class ChatBotPersistenceTests : AbpIntegratedTest<ChatBotEfTestModule>
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    [Fact]
    public async Task A_tenant_keeps_its_own_slug_and_cannot_see_another_tenant()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var definitions = GetRequiredService<IBotDefinitionAppService>();
            BotDefinitionDto created;
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                created = await definitions.CreateAsync(new CreateBotDefinitionInput
                {
                    Name = "Tenant A",
                    Slug = "shared-slug"
                });
            }

            using (GetRequiredService<ICurrentTenant>().Change(TenantB))
            {
                var other = await definitions.CreateAsync(new CreateBotDefinitionInput
                {
                    Name = "Tenant B",
                    Slug = "shared-slug"
                });
                other.Id.ShouldNotBe(created.Id);
                var visible = await definitions.GetListAsync(new GetBotDefinitionsInput { MaxResultCount = 20 });
                visible.Items.Select(item => item.Id).ShouldBe(new[] { other.Id });
            }
        });
    }

    [Fact]
    public async Task Published_tree_and_session_path_round_trip()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var definitions = GetRequiredService<IBotDefinitionAppService>();
                var flows = GetRequiredService<IBotIntakeFlowAppService>();
                var sessions = GetRequiredService<IBotSessionAppService>();
                var bot = await definitions.CreateAsync(new CreateBotDefinitionInput { Name = "Intake", Slug = "intake" });
                await definitions.EnableAsync(bot.Id);
                var flow = await flows.CreateAsync(new CreateBotIntakeFlowInput
                {
                    BotDefinitionId = bot.Id,
                    Steps = SampleSteps()
                });
                await flows.PublishAsync(flow.Id);

                var chatSessionId = Guid.NewGuid();
                var state = await sessions.StartAsync(new StartBotSessionInput
                {
                    BotDefinitionId = bot.Id,
                    ChatSessionId = chatSessionId,
                    ChannelType = BotChannelType.Chat
                });
                state.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);
                state.CurrentStepKey.ShouldBe("topic");

                state = await sessions.RecordAnswerAsync(state.Id, new RecordBotStepAnswerInput
                {
                    StepKey = "topic",
                    SelectedOptionValue = "billing",
                    QuestionMessageId = Guid.NewGuid()
                });
                state.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);
                state.CurrentStepKey.ShouldBe("billing");
                state.Path.Count.ShouldBe(2);
                state.Answers.Single().QuestionMessageId.ShouldNotBeNull();

                var reloaded = await GetRequiredService<IBotSessionStateRepository>().GetAsync(state.Id);
                reloaded.Path.Count.ShouldBe(2);
                reloaded.Answers.Single().SelectedOptionValue.ShouldBe("billing");
                reloaded.FlowVersion.ShouldBe(1);
            }
        });
    }

    [Fact]
    public async Task An_unpublished_version_that_was_published_stays_read_only()
    {
        Guid flowId = Guid.Empty;
        DateTime? publishedAt = null;
        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var definitions = GetRequiredService<IBotDefinitionAppService>();
                var flows = GetRequiredService<IBotIntakeFlowAppService>();
                var bot = await definitions.CreateAsync(new CreateBotDefinitionInput { Name = "Locked", Slug = "locked" });
                var flow = await flows.CreateAsync(new CreateBotIntakeFlowInput
                {
                    BotDefinitionId = bot.Id,
                    Steps = SampleSteps()
                });
                var published = await flows.PublishAsync(flow.Id);
                var unpublished = await flows.UnpublishAsync(flow.Id);
                unpublished.IsPublished.ShouldBeFalse();
                unpublished.PublishedAt.ShouldNotBeNull();
                unpublished.PublishedAt.ShouldBe(published.PublishedAt);
                flowId = flow.Id;
                publishedAt = unpublished.PublishedAt;

                var draft = await flows.CreateAsync(new CreateBotIntakeFlowInput
                {
                    BotDefinitionId = bot.Id,
                    Steps = SampleSteps()
                });
                draft.Version.ShouldBe(2);
                draft.PublishedAt.ShouldBeNull();
                var edited = await flows.SaveStepsAsync(draft.Id, new SaveBotIntakeFlowStepsInput { Steps = SampleSteps() });
                edited.Steps.Count.ShouldBe(3);
            }
        });

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                await GetRequiredService<IBotIntakeFlowAppService>().SaveStepsAsync(flowId, new SaveBotIntakeFlowStepsInput
                {
                    Steps = new List<BotIntakeStepInput>
                    {
                        new()
                        {
                            Key = "replacement",
                            StepType = BotIntakeStepType.Text,
                            Prompt = "Changed",
                            SortOrder = 0
                        }
                    }
                });
            }
        }));
        error.Code.ShouldBe(ChatBotErrorCodes.PublishedFlowImmutable);

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var loaded = await GetRequiredService<IBotIntakeFlowRepository>().GetAsync(flowId);
                loaded.IsPublished.ShouldBeFalse();
                loaded.PublishedAt.ShouldBe(publishedAt);
                loaded.Steps.Count.ShouldBe(3);
                loaded.FindStep("topic").ShouldNotBeNull();
                loaded.FindStep("replacement").ShouldBeNull();
            }
        });
    }

    [Fact]
    public async Task Invalid_answers_are_rejected_and_not_stored()
    {
        Guid sessionId = Guid.Empty;
        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var definitions = GetRequiredService<IBotDefinitionAppService>();
                var flows = GetRequiredService<IBotIntakeFlowAppService>();
                var sessions = GetRequiredService<IBotSessionAppService>();
                var bot = await definitions.CreateAsync(new CreateBotDefinitionInput { Name = "Checked", Slug = "checked" });
                await definitions.EnableAsync(bot.Id);
                var steps = SampleSteps();
                steps[0].AllowCustomAnswer = false;
                var flow = await flows.CreateAsync(new CreateBotIntakeFlowInput
                {
                    BotDefinitionId = bot.Id,
                    Steps = steps
                });
                await flows.PublishAsync(flow.Id);
                var state = await sessions.StartAsync(new StartBotSessionInput
                {
                    BotDefinitionId = bot.Id,
                    ChatSessionId = Guid.NewGuid(),
                    ChannelType = BotChannelType.Chat
                });
                sessionId = state.Id;
            }
        });

        var unknown = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                await GetRequiredService<IBotSessionAppService>().RecordAnswerAsync(sessionId, new RecordBotStepAnswerInput
                {
                    StepKey = "topic",
                    SelectedOptionValue = "missing"
                });
            }
        }));
        unknown.Code.ShouldBe(ChatBotErrorCodes.UnknownOption);

        var custom = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                await GetRequiredService<IBotSessionAppService>().RecordAnswerAsync(sessionId, new RecordBotStepAnswerInput
                {
                    StepKey = "topic",
                    AnswerText = "something else",
                    IsCustomAnswer = true
                });
            }
        }));
        custom.Code.ShouldBe(ChatBotErrorCodes.CustomAnswerNotAllowed);

        var wrongStep = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                await GetRequiredService<IBotSessionAppService>().RecordAnswerAsync(sessionId, new RecordBotStepAnswerInput
                {
                    StepKey = "billing",
                    AnswerText = "acct"
                });
            }
        }));
        wrongStep.Code.ShouldBe(ChatBotErrorCodes.UnexpectedStep);

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var sessions = GetRequiredService<IBotSessionAppService>();
                var loaded = await GetRequiredService<IBotSessionStateRepository>().GetAsync(sessionId);
                loaded.Answers.ShouldBeEmpty();
                loaded.CurrentStepKey.ShouldBe("topic");
                loaded.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);

                var stored = await sessions.RecordAnswerAsync(sessionId, new RecordBotStepAnswerInput
                {
                    StepKey = "topic",
                    SelectedOptionValue = "billing"
                });
                stored.Answers.Count.ShouldBe(1);
                stored.CurrentStepKey.ShouldBe("billing");
            }
        });
    }

    [Fact]
    public async Task Binding_read_model_never_returns_the_secret()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var definitions = GetRequiredService<IBotDefinitionAppService>();
                var bindings = GetRequiredService<IBotChannelBindingAppService>();
                var bot = await definitions.CreateAsync(new CreateBotDefinitionInput { Name = "Bound", Slug = "bound" });
                var created = await bindings.CreateAsync(new CreateBotChannelBindingInput
                {
                    BotDefinitionId = bot.Id,
                    ChannelType = BotChannelType.Telegram,
                    Presentation = BotPresentation.Chat,
                    BindingKey = "public-key",
                    ExternalBotId = "tg-1",
                    Secret = "bot-token-value"
                });
                created.HasSecret.ShouldBeTrue();
                created.ToString().ShouldNotContain("bot-token-value");

                var loaded = await bindings.GetAsync(created.Id);
                loaded.HasSecret.ShouldBeTrue();
                var stored = await GetRequiredService<IBotChannelBindingRepository>().GetAsync(created.Id);
                stored.EncryptedSecretsBlob.ShouldNotBeNullOrWhiteSpace();
                stored.EncryptedSecretsBlob.ShouldNotContain("bot-token-value");
            }
        });
    }

    [Fact]
    public async Task Question_card_round_trips_beside_the_chat_message_type()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var messageId = Guid.NewGuid();
                var sessionId = Guid.NewGuid();
                var message = new ChatMessage(messageId, TenantA, sessionId, "Which plan?", SufiChain.SufiPlatform.SufiCom.ChatMessageSenderKind.Assistant);
                message.MarkAsQuestionCard();
                await GetRequiredService<IChatMessageRepository>().InsertAsync(message, autoSave: true);

                var card = new ChatQuestionCard(Guid.NewGuid(), TenantA, messageId, sessionId, "Which plan?", true);
                card.AddReply(new ChatQuestionCardReply(Guid.NewGuid(), 0, "gold", "Gold"));
                card.RecordAnswer("gold", null, new DateTime(2026, 11, 8, 12, 0, 0, DateTimeKind.Utc));
                await GetRequiredService<IChatQuestionCardRepository>().InsertAsync(card, autoSave: true);

                var loaded = await GetRequiredService<IChatQuestionCardRepository>().FindByMessageIdAsync(messageId);
                loaded.ShouldNotBeNull();
                loaded!.Replies.Single().Label.ShouldBe("Gold");
                loaded.AnswerText.ShouldBe("Gold");
                loaded.AllowCustomAnswer.ShouldBeTrue();
                (await GetRequiredService<IChatMessageRepository>().GetAsync(messageId))
                    .GetMetadata()!.ContentKind.ShouldBe(ChatMessageContentKind.QuestionCard);
            }
        });
    }

    private async Task WithUnitOfWorkAsync(Func<Task> action)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        await action();
        await uow.CompleteAsync();
    }

    private static List<BotIntakeStepInput> SampleSteps()
    {
        return new List<BotIntakeStepInput>
        {
            new()
            {
                Key = "topic",
                StepType = BotIntakeStepType.QuestionCard,
                Presentation = BotPresentation.Chat,
                Prompt = "What do you need?",
                SortOrder = 0,
                AllowCustomAnswer = true,
                DefaultNextStepKey = "billing",
                Options = new List<BotIntakeStepOptionInput>
                {
                    new() { SortOrder = 0, Value = "billing", Label = "Billing", NextStepKey = "billing" },
                    new() { SortOrder = 1, Value = "other", Label = "Other", NextStepKey = "thanks" }
                },
                BranchRules = new List<BotIntakeBranchRuleInput>
                {
                    new()
                    {
                        SortOrder = 0,
                        ConditionKind = BotBranchConditionKind.OptionEquals,
                        ConditionValue = "billing",
                        NextStepKey = "billing"
                    }
                }
            },
            new()
            {
                Key = "billing",
                StepType = BotIntakeStepType.Text,
                Presentation = BotPresentation.Chat,
                Prompt = "Account number?",
                SortOrder = 1
            },
            new()
            {
                Key = "thanks",
                StepType = BotIntakeStepType.Content,
                Presentation = BotPresentation.Both,
                Prompt = "Thanks",
                SortOrder = 2
            }
        };
    }
}

public class AllowChatBotFeatureChecker : IFeatureChecker
{
    public Task<string?> GetOrNullAsync(string name) => Task.FromResult<string?>("true");

    public Task<bool> IsEnabledAsync(string name) => Task.FromResult(true);

    public Task<Dictionary<string, bool>> IsEnabledAsync(string[] names)
    {
        var result = new Dictionary<string, bool>();
        foreach (var name in names)
        {
            result[name] = true;
        }

        return Task.FromResult(result);
    }
}

public class AllowChatBotPermissionChecker : IPermissionChecker
{
    public Task<bool> IsGrantedAsync(string name) => Task.FromResult(true);

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string name) => Task.FromResult(true);

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names)
    {
        return IsGrantedAsync(null, names);
    }

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string[] names)
    {
        var result = new MultiplePermissionGrantResult();
        foreach (var name in names)
        {
            result.Result[name] = PermissionGrantResult.Granted;
        }

        return Task.FromResult(result);
    }
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(SufiComChatBotApplicationModule),
    typeof(SufiComChatBotEntityFrameworkCoreModule),
    typeof(SufiComChatEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreSqliteModule))]
public class ChatBotEfTestModule : AbpModule
{
    private SqliteConnection _connection = null!;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Singleton<IFeatureChecker, AllowChatBotFeatureChecker>());
        context.Services.Replace(ServiceDescriptor.Singleton<IPermissionChecker, AllowChatBotPermissionChecker>());

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = "Data Source=:memory:";
            options.ConnectionStrings[ChatBotDbProperties.ConnectionStringName] = "Data Source=:memory:";
            options.ConnectionStrings[SufiComChatDbProperties.ConnectionStringName] = "Data Source=:memory:";
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration => configuration.DbContextOptions.UseSqlite(_connection)));
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        context.ServiceProvider.GetRequiredService<ChatBotDbContext>()
            .GetService<IRelationalDatabaseCreator>()!
            .CreateTables();
        context.ServiceProvider.GetRequiredService<SufiComChatDbContext>()
            .GetService<IRelationalDatabaseCreator>()!
            .CreateTables();
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _connection.Dispose();
    }
}
