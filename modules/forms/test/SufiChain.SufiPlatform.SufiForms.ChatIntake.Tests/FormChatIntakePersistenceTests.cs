using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mongo2Go;
using MongoDB.Driver;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.LiveChat;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.MongoDB;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.MongoDB;
using SufiChain.SufiPlatform.SufiForms.Records;
using System.Data;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Caching;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormChatIntakeEfTests : AbpIntegratedTest<FormChatIntakeEfModule>
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    [Fact]
    public async Task Branch_rules_submission_link_and_inbox_intake_round_trip()
    {
        var sessionId = Guid.NewGuid();
        var recordId = Guid.NewGuid();
        var formId = Guid.NewGuid();

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var definition = SampleDefinition(formId);
                await GetRequiredService<IFormDefinitionRepository>().InsertAsync(definition, autoSave: true);

                var record = new FormRecord(recordId, TenantA, definition.Id, definition.Key, definition.SchemaVersion, "{\"topic\":\"billing\"}");
                record.SetChatSessionId(sessionId);
                await GetRequiredService<IFormRecordRepository>().InsertAsync(record, autoSave: true);

                var session = new ChatSession(sessionId, TenantA, "Visitor", AccessMode.PublicAnonymous, ConversationKind.Direct, ChannelOrigin.Web);
                session.SetFormRecordId(recordId);
                await GetRequiredService<IChatSessionRepository>().InsertAsync(session, autoSave: true);

                var inbox = new LiveChatInboxConfig(Guid.NewGuid(), Guid.NewGuid(), "Support", "support", true, false, TenantA);
                inbox.SetIntake(definition.Id, true, new[] { "fa", "en" });
                await GetRequiredService<IRepository<LiveChatInboxConfig, Guid>>().InsertAsync(inbox, autoSave: true);
            }
        });

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var loaded = await GetRequiredService<IFormDefinitionRepository>().GetAsync(formId);
                loaded.Fields.Count.ShouldBe(2);
                loaded.Pages.Single().Key.ShouldBe("details");
                loaded.FindField("topic")!.BranchRules.Single().Action.ShouldBe(FormBranchAction.Next);
                loaded.FindField("topic")!.BranchRules.Single().TargetKey.ShouldBe("billing");
                loaded.FindPage("details")!.BranchRules.Single().Action.ShouldBe(FormBranchAction.Show);

                (await GetRequiredService<IFormRecordRepository>().GetAsync(recordId)).ChatSessionId.ShouldBe(sessionId);
                (await GetRequiredService<IChatSessionRepository>().GetAsync(sessionId)).FormRecordId.ShouldBe(recordId);

                var inboxes = await GetRequiredService<IRepository<LiveChatInboxConfig, Guid>>().GetListAsync();
                var inbox = inboxes.Single();
                inbox.IntakeFormDefinitionId.ShouldBe(formId);
                inbox.LanguageStepEnabled.ShouldBeTrue();
                inbox.OfferedLanguages.ShouldBe(new[] { "fa", "en" });
            }
        });
    }

    [Fact]
    public async Task Updating_a_form_keeps_existing_field_and_page_rules()
    {
        var formId = Guid.NewGuid();
        var topicId = Guid.NewGuid();
        var billingId = Guid.NewGuid();
        var pageId = Guid.NewGuid();
        var keptFieldRuleId = Guid.NewGuid();
        var removedFieldRuleId = Guid.NewGuid();
        var addedFieldRuleId = Guid.NewGuid();
        var pageRuleId = Guid.NewGuid();

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var definition = new FormDefinition(formId, TenantA, "intake", "Intake", "Intake");
                var topic = new FormField(topicId, "topic", FormFieldType.Select, "Topic");
                topic.ReplaceBranchRules(
                    new[]
                    {
                        new FormFieldBranchRule(keptFieldRuleId, 0, FormBranchConditionKind.OptionEquals, FormBranchAction.Next, "billing", conditionValue: "billing"),
                        new FormFieldBranchRule(removedFieldRuleId, 1, FormBranchConditionKind.Always, FormBranchAction.Skip, null)
                    },
                    TenantA);
                definition.AddField(topic);
                definition.AddField(new FormField(billingId, "billing", FormFieldType.Text, "Billing"));
                var page = new FormPage(pageId, "details", "Details");
                page.ReplaceBranchRules(
                    new[]
                    {
                        new FormPageBranchRule(pageRuleId, 0, FormBranchConditionKind.FieldEquals, FormBranchAction.Show, null, "topic", "billing")
                    },
                    TenantA);
                definition.AddPage(page);
                await GetRequiredService<IFormDefinitionRepository>().InsertAsync(definition, autoSave: true);
            }
        });

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var updated = await GetRequiredService<FormDefinitionAppService>().UpdateAsync(formId, new CreateUpdateFormDefinitionDto
                {
                    Key = "intake",
                    Name = "Intake",
                    DisplayName = "Intake",
                    IsActive = true,
                    Fields = new List<CreateUpdateFormFieldDto>
                    {
                        new()
                        {
                            Id = topicId,
                            Name = "topic",
                            FieldType = FormFieldType.Select,
                            DisplayName = "Topic",
                            BranchRules = new List<FormBranchRuleInput>
                            {
                                new()
                                {
                                    Id = keptFieldRuleId,
                                    SortOrder = 2,
                                    ConditionKind = FormBranchConditionKind.AnswerContains,
                                    ConditionValue = "paid",
                                    Action = FormBranchAction.Skip
                                },
                                new()
                                {
                                    Id = addedFieldRuleId,
                                    SortOrder = 3,
                                    ConditionKind = FormBranchConditionKind.Always,
                                    Action = FormBranchAction.Next,
                                    TargetKey = "billing"
                                }
                            }
                        },
                        new()
                        {
                            Id = billingId,
                            Name = "billing",
                            FieldType = FormFieldType.Text,
                            DisplayName = "Billing"
                        }
                    },
                    Pages = new List<CreateUpdateFormPageDto>
                    {
                        new()
                        {
                            Id = pageId,
                            Key = "details",
                            DisplayName = "Details",
                            BranchRules = new List<FormBranchRuleInput>
                            {
                                new()
                                {
                                    Id = pageRuleId,
                                    SortOrder = 1,
                                    ConditionKind = FormBranchConditionKind.FieldEquals,
                                    ConditionFieldKey = "topic",
                                    ConditionValue = "paid",
                                    Action = FormBranchAction.Next,
                                    TargetKey = "billing"
                                }
                            }
                        }
                    }
                });

                updated.Fields.Single(field => field.Name == "topic").BranchRules.Select(rule => rule.Id)
                    .ShouldBe(new[] { keptFieldRuleId, addedFieldRuleId }, ignoreOrder: true);
                updated.Pages.Single().BranchRules.Single().Id.ShouldBe(pageRuleId);
            }
        });

        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var loaded = await GetRequiredService<IFormDefinitionRepository>().GetAsync(formId);
                var topicRules = loaded.FindField("topic")!.BranchRules.OrderBy(rule => rule.SortOrder).ToList();
                topicRules.Count.ShouldBe(2);
                topicRules[0].Id.ShouldBe(keptFieldRuleId);
                topicRules[0].ConditionKind.ShouldBe(FormBranchConditionKind.AnswerContains);
                topicRules[0].ConditionValue.ShouldBe("paid");
                topicRules[0].Action.ShouldBe(FormBranchAction.Skip);
                topicRules[0].TargetKey.ShouldBeNull();
                topicRules[1].Id.ShouldBe(addedFieldRuleId);
                topicRules[1].Action.ShouldBe(FormBranchAction.Next);
                topicRules[1].TargetKey.ShouldBe("billing");
                topicRules.ShouldNotContain(rule => rule.Id == removedFieldRuleId);

                var pageRule = loaded.FindPage("details")!.BranchRules.Single();
                pageRule.Id.ShouldBe(pageRuleId);
                pageRule.Action.ShouldBe(FormBranchAction.Next);
                pageRule.ConditionValue.ShouldBe("paid");
                pageRule.TargetKey.ShouldBe("billing");
            }
        });
    }

    private static FormDefinition SampleDefinition(Guid id)
    {
        var definition = new FormDefinition(id, TenantA, "intake", "Intake", "Intake");
        var topic = new FormField(Guid.NewGuid(), "topic", FormFieldType.Select, "Topic");
        topic.ReplaceBranchRules(
            new[]
            {
                new FormFieldBranchRule(Guid.NewGuid(), 0, FormBranchConditionKind.OptionEquals, FormBranchAction.Next, "billing", conditionValue: "billing")
            },
            TenantA);
        definition.AddField(topic);
        definition.AddField(new FormField(Guid.NewGuid(), "billing", FormFieldType.Text, "Billing"));
        var page = new FormPage(Guid.NewGuid(), "details", "Details");
        page.ReplaceBranchRules(
            new[]
            {
                new FormPageBranchRule(Guid.NewGuid(), 0, FormBranchConditionKind.FieldEquals, FormBranchAction.Show, null, "topic", "billing")
            },
            TenantA);
        definition.AddPage(page);
        definition.ValidateBranchGraph();
        return definition;
    }

    private async Task WithUnitOfWorkAsync(Func<Task> action)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        await action();
        await uow.CompleteAsync();
    }
}

public class FormChatIntakeMongoTests : AbpIntegratedTest<FormChatIntakeMongoModule>
{
    private static readonly Guid TenantA = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc3");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    [Fact]
    public async Task Branch_rules_submission_link_and_inbox_intake_round_trip_in_mongo()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(TenantA))
            {
                var formId = Guid.NewGuid();
                var definition = new FormDefinition(formId, TenantA, "mongo-intake", "Intake", "Intake");
                var topic = new FormField(Guid.NewGuid(), "topic", FormFieldType.Select, "Topic");
                topic.ReplaceBranchRules(
                    new[]
                    {
                        new FormFieldBranchRule(Guid.NewGuid(), 0, FormBranchConditionKind.AnswerContains, FormBranchAction.Skip, null, conditionValue: "stop")
                    },
                    TenantA);
                definition.AddField(topic);
                await GetRequiredService<IFormDefinitionRepository>().InsertAsync(definition, autoSave: true);

                var sessionId = Guid.NewGuid();
                var record = new FormRecord(Guid.NewGuid(), TenantA, formId, definition.Key, 1, "{}");
                record.SetChatSessionId(sessionId);
                await GetRequiredService<IFormRecordRepository>().InsertAsync(record, autoSave: true);

                var session = new ChatSession(sessionId, TenantA, null, AccessMode.PublicAnonymous, ConversationKind.Direct, ChannelOrigin.Web);
                session.SetFormRecordId(record.Id);
                await GetRequiredService<IChatSessionRepository>().InsertAsync(session, autoSave: true);

                var inbox = new LiveChatInboxConfig(Guid.NewGuid(), Guid.NewGuid(), "Mongo", "mongo", true, false, TenantA);
                await GetRequiredService<IRepository<LiveChatInboxConfig, Guid>>().InsertAsync(inbox, autoSave: true);

                var loaded = await GetRequiredService<IFormDefinitionRepository>().GetAsync(formId);
                loaded.FindField("topic")!.BranchRules.Single().Action.ShouldBe(FormBranchAction.Skip);
                (await GetRequiredService<IFormRecordRepository>().GetAsync(record.Id)).ChatSessionId.ShouldBe(sessionId);
                (await GetRequiredService<IChatSessionRepository>().GetAsync(sessionId)).FormRecordId.ShouldBe(record.Id);

                var storedInbox = await GetRequiredService<IRepository<LiveChatInboxConfig, Guid>>().GetAsync(inbox.Id);
                storedInbox.IntakeFormDefinitionId.ShouldBeNull();
                storedInbox.LanguageStepEnabled.ShouldBeFalse();
                storedInbox.OfferedLanguages.ShouldBeEmpty();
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

public static class FormChatIntakeMongoRunner
{
    private static readonly Lazy<MongoDbRunner> Runner = new(() =>
    {
        var runner = MongoDbRunner.Start();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => runner.Dispose();
        return runner;
    });

    public static string ConnectionString { get; } = new MongoUrlBuilder(Runner.Value.ConnectionString)
    {
        DatabaseName = "FormChatIntakeTests"
    }.ToString();
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(AbpCachingModule),
    typeof(SufiFormsEntityFrameworkCoreModule),
    typeof(SufiComChatEntityFrameworkCoreModule),
    typeof(HelpDeskLiveChatEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreSqliteModule))]
public class FormChatIntakeEfModule : AbpModule
{
    private SqliteConnection _connection = null!;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = "Data Source=:memory:";
            options.ConnectionStrings[SufiFormsDbProperties.ConnectionStringName] = "Data Source=:memory:";
            options.ConnectionStrings[SufiComChatDbProperties.ConnectionStringName] = "Data Source=:memory:";
            options.ConnectionStrings[HelpDeskLiveChatDbProperties.ConnectionStringName] = "Data Source=:memory:";
            options.ConnectionStrings[SufiHelpDeskDbProperties.ConnectionStringName] = "Data Source=:memory:";
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration => configuration.DbContextOptions.UseSqlite(_connection)));
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
        context.Services.AddSingleton<IObjectMapper, FormChatIntakeObjectMapper>();
        context.Services.AddSingleton<IDistributedEventBus>(NullDistributedEventBus.Instance);
        context.Services.AddTransient<FormSchemaCache>();
        context.Services.AddTransient<FormDefinitionAppService>(sp =>
        {
            var service = ActivatorUtilities.CreateInstance<FormDefinitionAppService>(sp);
            service.LazyServiceProvider = sp.GetRequiredService<IAbpLazyServiceProvider>();
            return service;
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        CreateTables(context.ServiceProvider.GetRequiredService<FormsDbContext>());
        CreateTables(context.ServiceProvider.GetRequiredService<SufiComChatDbContext>());
        CreateTables(context.ServiceProvider.GetRequiredService<LiveChatDbContext>());
    }

    private static void CreateTables(DbContext dbContext)
    {
        // WidgetOptions is stored as nvarchar(max) for SQL Server. SQLite rejects that token.
        var script = dbContext.Database.GenerateCreateScript()
            .Replace("nvarchar(max)", "TEXT", StringComparison.Ordinal);
        var connection = dbContext.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            connection.Open();
        }

        using var command = connection.CreateCommand();
        command.CommandText = script;
        command.ExecuteNonQuery();
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _connection.Dispose();
    }
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(SufiFormsMongoDbModule),
    typeof(SufiComChatMongoDbModule),
    typeof(HelpDeskLiveChatMongoDbModule))]
public class FormChatIntakeMongoModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var connectionString = FormChatIntakeMongoRunner.ConnectionString;
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connectionString;
            options.ConnectionStrings[SufiFormsDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[ChatDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[HelpDeskLiveChatDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[SufiHelpDeskDbProperties.ConnectionStringName] = connectionString;
        });
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled);
    }
}

public class FormChatIntakeObjectMapper : IObjectMapper, IAutoObjectMappingProvider
{
    public IAutoObjectMappingProvider AutoObjectMappingProvider => this;

    public TDestination Map<TDestination>(object source)
    {
        return MapCore<TDestination>(source);
    }

    public TDestination Map<TSource, TDestination>(object source)
    {
        return MapCore<TDestination>(source);
    }

    private static TDestination MapCore<TDestination>(object source)
    {
        if (source is FormDefinition definition && typeof(TDestination) == typeof(FormDefinitionDto))
        {
            return (TDestination)(object)MapDefinition(definition);
        }

        throw new NotSupportedException(typeof(TDestination).FullName);
    }

    public TDestination Map<TSource, TDestination>(TSource source)
    {
        return Map<TDestination>(source!);
    }

    public TDestination Map<TSource, TDestination>(TSource source, TDestination destination)
    {
        return Map<TDestination>(source!);
    }

    private static FormDefinitionDto MapDefinition(FormDefinition definition)
    {
        return new FormDefinitionDto
        {
            Id = definition.Id,
            Key = definition.Key,
            Name = definition.Name,
            DisplayName = definition.DisplayName,
            Description = definition.Description,
            SchemaVersion = definition.SchemaVersion,
            PublishState = definition.PublishState,
            TagScope = definition.TagScope,
            IsActive = definition.IsActive,
            Fields = definition.Fields.Select(field => new FormFieldDto
            {
                Id = field.Id,
                Name = field.Name,
                FieldType = field.FieldType,
                DisplayName = field.DisplayName,
                DisplayNameKey = field.DisplayNameKey,
                IsRequired = field.IsRequired,
                IsIndexable = field.IsIndexable,
                DisplayOrder = field.DisplayOrder,
                OptionsJson = field.OptionsJson,
                BranchRules = field.BranchRules.Select(MapRule).ToList()
            }).ToList(),
            Pages = definition.Pages.Select(page => new FormPageDto
            {
                Id = page.Id,
                Key = page.Key,
                DisplayName = page.DisplayName,
                DisplayOrder = page.DisplayOrder,
                BranchRules = page.BranchRules.Select(MapRule).ToList()
            }).ToList()
        };
    }

    private static FormBranchRuleDto MapRule(IFormBranchRule rule)
    {
        return new FormBranchRuleDto
        {
            Id = rule.Id,
            SortOrder = rule.SortOrder,
            ConditionKind = rule.ConditionKind,
            ConditionFieldKey = rule.ConditionFieldKey,
            ConditionValue = rule.ConditionValue,
            Action = rule.Action,
            TargetKey = rule.TargetKey
        };
    }
}
