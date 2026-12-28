using System.Reflection;
using System.Security.Claims;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Application.Tests.Ai;

/// <summary>
/// sufi-chain#384 slice 2: LiveChat AI turns run as an explicit anonymous principal,
/// never as whatever user happens to be ambient (operator, admin, background job).
/// </summary>
public class LiveChatAiTurnIdentityTests
{
    [Fact]
    public void Visitor_turn_drops_ambient_signed_in_principal_and_restores_it_after()
    {
        var accessor = new ThreadCurrentPrincipalAccessor();
        var handler = CreateHandler(accessor);
        var begin = typeof(LiveChatAiReplyHandler).GetMethod("BeginAnonymousVisitorTurn",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        var operatorId = Guid.NewGuid().ToString();
        var op = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(AbpClaimTypes.UserId, operatorId) }, "test"));

        using (accessor.Change(op))
        {
            using (((IDisposable)begin.Invoke(handler, null)!))
            {
                accessor.Principal.ShouldNotBeNull();
                accessor.Principal!.Identity!.IsAuthenticated.ShouldBeFalse();
                accessor.Principal.FindFirst(AbpClaimTypes.UserId).ShouldBeNull();
            }

            accessor.Principal!.FindFirst(AbpClaimTypes.UserId)!.Value.ShouldBe(operatorId);
        }
    }

    [Fact]
    public void Turn_without_sender_never_falls_back_to_session_creator()
    {
        SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages.ChatAssistantMessageHandler
            .ResolveTurnSenderUserId(null, null).ShouldBeNull();

        var eventSender = Guid.NewGuid();
        var storedSender = Guid.NewGuid();
        SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages.ChatAssistantMessageHandler
            .ResolveTurnSenderUserId(eventSender, storedSender).ShouldBe(eventSender);
        SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages.ChatAssistantMessageHandler
            .ResolveTurnSenderUserId(null, storedSender).ShouldBe(storedSender);
    }

    private static LiveChatAiReplyHandler CreateHandler(ICurrentPrincipalAccessor accessor)
    {
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<ICurrentPrincipalAccessor>().Returns(accessor);
        var ctor = typeof(LiveChatAiReplyHandler).GetConstructors()
            .OrderByDescending(c => c.GetParameters().Length)
            .First();
        var args = ctor.GetParameters().Select(p =>
            p.ParameterType == typeof(IAbpLazyServiceProvider) ? lazy
            : p.ParameterType.IsInterface ? Substitute.For(new[] { p.ParameterType }, Array.Empty<object>())
            : p.HasDefaultValue ? p.DefaultValue
            : null).ToArray();
        return (LiveChatAiReplyHandler)ctor.Invoke(args);
    }
}
