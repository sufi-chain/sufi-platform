using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

/// <summary>
/// HDK-08. The saved-draft rail must commit the operator line before the model
/// call, so the assistant transcript lookup is not blocked by that insert.
/// </summary>
public class KbEditorAiTranscriptLockTests
{
    [Fact]
    public void SendMessage_DoesNotKeepARequestTransactionAcrossTheModelCall()
    {
        var attribute = typeof(KBEditorAiModeratorAppService)
            .GetMethod(nameof(KBEditorAiModeratorAppService.SendMessageAsync))!
            .GetCustomAttribute<UnitOfWorkAttribute>();

        attribute.ShouldNotBeNull();
        attribute!.IsTransactional.ShouldBe(false);
    }

    [Fact]
    public async Task SendMessage_CommitsOperatorLineBeforeTheModelCall()
    {
        var events = new List<string>();
        var articleId = Guid.Parse("00666c41-947f-fdad-35a1-3a253012a271");
        var projectId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var sessionId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var hooshvareId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var workspaceId = Guid.Parse("44444444-4444-4444-4444-444444444444");

        var article = new KBArticle(articleId, projectId, Guid.NewGuid());
        article.AddTranslation(Guid.NewGuid(), "fa", "پیش‌نویس", "draft", "First paragraph.");

        var articles = Substitute.For<IKBArticleRepository>();
        articles.GetAsync(articleId, true, Arg.Any<CancellationToken>()).Returns(article);

        var chat = Substitute.For<IChatIntegrationService>();
        chat.GetSessionAsync(sessionId).Returns(new ChatSessionDto
        {
            Id = sessionId,
            AssistantId = hooshvareId,
            AssistantWorkspaceId = workspaceId,
            AssistantWorkspaceName = "workspace",
            Title = "draft"
        });
        chat.PostOperatorMessageAsync(Arg.Any<PostOperatorMessageInput>())
            .Returns(_ =>
            {
                events.Add("user");
                return Task.FromResult(Guid.NewGuid());
            });
        chat.GetMessagesAsync(Arg.Any<GetChatMessageListInput>())
            .Returns(new PagedResultDto<ChatMessageDto>(0, []));
        chat.PostBotMessageAsync(Arg.Any<PostBotMessageInput>())
            .Returns(_ =>
            {
                events.Add("assistant");
                return Task.FromResult(Guid.NewGuid());
            });

        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                events.Add("model");
                return new HooshvareRuntimeResultDto { Message = "A clearer first paragraph." };
            });

        var resolver = Substitute.For<IKbArticleEditorHooshvareResolver>();
        resolver.ResolveAsync(projectId).Returns(new ArticleEditorHooshvareDto
        {
            Id = hooshvareId,
            DisplayName = "Article editor",
            WorkspaceId = workspaceId,
            WorkspaceName = "workspace"
        });

        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.CompleteAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                events.Add("commit");
                return Task.CompletedTask;
            });
        var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
        unitOfWorkManager
            .Begin(Arg.Is<AbpUnitOfWorkOptions>(options => options.IsTransactional), true)
            .Returns(unitOfWork);

        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 27, 16, 59, 48, DateTimeKind.Utc));
        var currentUser = Substitute.For<ICurrentUser>();

        var app = new KBEditorAiModeratorAppService(
            articles,
            Substitute.For<SufiChain.SufiPlatform.HelpDesk.Ai.IHelpDeskAiWorkspaceResolver>(),
            runtime,
            chat,
            Substitute.For<SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks.IConversationLinkAppService>(),
            Substitute.For<SufiChain.SufiPlatform.SufiAI.ISufiAIAudioService>(),
            Substitute.For<SufiChain.SufiPlatform.HelpDesk.Ai.IHelpDeskAiWorkspaceRuntimeResolver>(),
            resolver);
        var services = new ServiceCollection();
        services.AddSingleton(unitOfWorkManager);
        services.AddSingleton(clock);
        services.AddSingleton(currentUser);
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        app.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        var result = await app.SendMessageAsync(new SendEditorAiMessageInput
        {
            ArticleId = articleId,
            ProjectId = projectId,
            SessionId = sessionId,
            LanguageCode = "fa",
            Action = EditorAiActionType.Rewrite,
            Message = "Improve the first paragraph to be clearer.",
            ArticleContent = "First paragraph."
        });

        events.ShouldBe(new[] { "user", "commit", "model", "assistant" });
        result.Content.ShouldBe("A clearer first paragraph.");
        await unitOfWork.Received(1).CompleteAsync(Arg.Any<CancellationToken>());
    }
}
