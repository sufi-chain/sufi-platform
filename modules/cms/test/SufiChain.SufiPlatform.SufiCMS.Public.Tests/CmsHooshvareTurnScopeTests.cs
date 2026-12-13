using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>
/// sufi-chain#340 B1 (stage 2026-10-18 23:16:47 and 23:19:24): a long Writer turn outlived the Blazor circuit
/// scope it ran on and failed with ObjectDisposedException at its next lazy resolution.
/// </summary>
public class CmsHooshvareTurnScopeTests
{
    private static readonly Guid UserId = Guid.Parse("a11ce000-0000-0000-0000-000000000001");
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    [Fact]
    public async Task Circuit_scoped_turn_fails_when_the_circuit_is_disposed_mid_turn()
    {
        using var h = new Harness();
        var circuit = h.Root.CreateScope();
        var runtime = circuit.ServiceProvider.GetRequiredService<IHooshvareRuntimeAppService>();

        var turn = runtime.SendAsync(new HooshvareRuntimeRequestDto());
        circuit.Dispose();           // user reloads / leaves the page while the model is still replying
        h.ModelReplied.SetResult();  // reply arrives; the turn resolves its next lazy dependency

        await Should.ThrowAsync<ObjectDisposedException>(turn);
    }

    [Fact]
    public async Task Turn_runner_finishes_the_turn_after_the_circuit_is_disposed()
    {
        using var h = new Harness();
        var circuit = h.Root.CreateScope();
        ICmsHooshvareTurnRunner runner;
        Task<HooshvareRuntimeResultDto> turn;
        var accessor = circuit.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var tenant = circuit.ServiceProvider.GetRequiredService<ICurrentTenant>();
        using (accessor.Change(Principal()))
        using (tenant.Change(TenantId))
        {
            runner = circuit.ServiceProvider.GetRequiredService<ICmsHooshvareTurnRunner>();
            turn = runner.SendAsync(new HooshvareRuntimeRequestDto());
        }

        circuit.Dispose();
        h.ModelReplied.SetResult();

        var result = await turn;
        result.Message.ShouldBe("reply");
        h.SeenUserId.ShouldBe(UserId);
        h.SeenTenantId.ShouldBe(TenantId);
    }

    [Fact]
    public async Task Conversation_sends_through_the_turn_runner_when_one_is_set()
    {
        var runner = Substitute.For<ICmsHooshvareTurnRunner>();
        runner.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "via runner" });
        var circuitRuntime = Substitute.For<IHooshvareRuntimeAppService>();
        var conversation = CmsHooshvareConversationReplyTests.CreateConversation(circuitRuntime);
        conversation.TurnRunner = runner;

        (await conversation.SendAsync(new SufiChain.SufiPlatform.SufiCom.Chat.Composer.ChatComposerSendRequest { Body = "hi" },
            new System.Collections.Generic.Dictionary<string, string>(), "failed")).ShouldBeTrue();

        conversation.LatestReply.ShouldBe("via runner");
        await circuitRuntime.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    private static ClaimsPrincipal Principal() => new(new ClaimsIdentity(new[]
    {
        new Claim(AbpClaimTypes.UserId, UserId.ToString()),
        new Claim(AbpClaimTypes.TenantId, TenantId.ToString())
    }, "test"));

    private sealed class LateDependency;

    private sealed class Harness : IDisposable
    {
        public Harness()
        {
            var services = new ServiceCollection();
            services.AddSingleton<ICurrentTenantAccessor>(AsyncLocalCurrentTenantAccessor.Instance);
            services.AddTransient<ICurrentTenant, CurrentTenant>();
            services.AddSingleton<ICurrentPrincipalAccessor, ThreadCurrentPrincipalAccessor>();
            services.AddScoped<LateDependency>();
            services.AddScoped<IHooshvareRuntimeAppService>(sp =>
            {
                var runtime = Substitute.For<IHooshvareRuntimeAppService>();
                runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
                    .Returns(async _ =>
                    {
                        await ModelReplied.Task;
                        // Mirrors LazyServiceProvider.LazyGetRequiredService<HooshvareReplyCheck>() at line 353.
                        sp.GetRequiredService<LateDependency>();
                        var principal = sp.GetRequiredService<ICurrentPrincipalAccessor>().Principal;
                        SeenUserId = Guid.TryParse(principal?.FindFirst(AbpClaimTypes.UserId)?.Value, out var id) ? id : null;
                        SeenTenantId = sp.GetRequiredService<ICurrentTenant>().Id;
                        return new HooshvareRuntimeResultDto { Message = "reply" };
                    });
                return runtime;
            });
            services.AddTransient<ICmsHooshvareTurnRunner, CmsHooshvareTurnRunner>();
            var rootProvider = Substitute.For<IRootServiceProvider>();
            services.AddSingleton(rootProvider);
            Root = services.BuildServiceProvider();
            rootProvider.GetService(Arg.Any<Type>()).Returns(ci => Root.GetService((Type)ci[0]));
        }

        public ServiceProvider Root { get; }
        public TaskCompletionSource ModelReplied { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Guid? SeenUserId { get; private set; }
        public Guid? SeenTenantId { get; private set; }

        public void Dispose() => Root.Dispose();
    }
}
