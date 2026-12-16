using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;

public class BotChannelWebhookTests
{
    private readonly IBotChannelBindingRepository _bindings = Substitute.For<IBotChannelBindingRepository>();
    private readonly IBotDefinitionRepository _definitions = Substitute.For<IBotDefinitionRepository>();
    private readonly IdentityEncryption _encryption = new();
    private readonly ITelegramWebhookSetupService _webhook = Substitute.For<ITelegramWebhookSetupService>();

    public BotChannelWebhookTests()
    {
        _webhook.SetWebhookAsync(Arg.Any<TelegramWebhookSetupRequest>(), Arg.Any<CancellationToken>())
            .Returns(TelegramWebhookSetupStatus.Registered);
    }

    [Fact]
    public void RegisterWebhook_is_gated_by_the_binding_manage_permission()
    {
        var policy = typeof(BotChannelBindingAppService)
            .GetMethod(nameof(BotChannelBindingAppService.RegisterWebhookAsync))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: false)
            .Cast<AuthorizeAttribute>()
            .Single()
            .Policy;

        policy.ShouldBe(ChatBotPermissions.Bindings.Manage);
    }

    [Fact]
    public async Task Create_enabled_telegram_binding_registers_the_webhook()
    {
        var created = await CreateService().CreateAsync(TelegramInput(enabled: true));

        created.WebhookUrlMissing.ShouldBeFalse();
        await _webhook.Received(1).SetWebhookAsync(
            Arg.Is<TelegramWebhookSetupRequest>(request => request.BotToken == "123:token" && request.WebhookSecret == "hook"),
            Arg.Any<CancellationToken>());
        await _webhook.DidNotReceive().DeleteWebhookAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_disabled_telegram_binding_does_not_touch_the_webhook()
    {
        await CreateService().CreateAsync(TelegramInput(enabled: false));

        await _webhook.DidNotReceive().SetWebhookAsync(Arg.Any<TelegramWebhookSetupRequest>(), Arg.Any<CancellationToken>());
        await _webhook.DidNotReceive().DeleteWebhookAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_still_saves_when_the_webhook_url_is_missing()
    {
        _webhook.SetWebhookAsync(Arg.Any<TelegramWebhookSetupRequest>(), Arg.Any<CancellationToken>())
            .Returns(TelegramWebhookSetupStatus.MissingWebhookUrl);

        var created = await CreateService().CreateAsync(TelegramInput(enabled: true));

        created.IsEnabled.ShouldBeTrue();
        created.WebhookUrlMissing.ShouldBeTrue();
        await _bindings.Received(1).InsertAsync(Arg.Any<BotChannelBinding>(), true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_enable_uses_the_stored_token()
    {
        var binding = StoredTelegramBinding();
        binding.Disable();
        _bindings.GetAsync(binding.Id).Returns(binding);
        _bindings.FindByBindingKeyAsync("qa-chat").Returns(binding);

        var updated = await CreateService().UpdateAsync(binding.Id, TelegramUpdate(enabled: true));

        updated.IsEnabled.ShouldBeTrue();
        updated.WebhookUrlMissing.ShouldBeFalse();
        await _webhook.Received(1).SetWebhookAsync(
            Arg.Is<TelegramWebhookSetupRequest>(request =>
                request.BindingId == binding.Id && request.BotToken == "123:token" && request.WebhookSecret == "hook"),
            Arg.Any<CancellationToken>());
        await _webhook.DidNotReceive().DeleteWebhookAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_disable_deletes_the_webhook_and_keeps_the_row()
    {
        var binding = StoredTelegramBinding();
        _bindings.GetAsync(binding.Id).Returns(binding);
        _bindings.FindByBindingKeyAsync("qa-chat").Returns(binding);

        var updated = await CreateService().UpdateAsync(binding.Id, TelegramUpdate(enabled: false));

        updated.IsEnabled.ShouldBeFalse();
        updated.WebhookUrlMissing.ShouldBeFalse();
        await _webhook.DidNotReceive().SetWebhookAsync(Arg.Any<TelegramWebhookSetupRequest>(), Arg.Any<CancellationToken>());
        await _webhook.Received(1).DeleteWebhookAsync("123:token", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_disable_still_saves_when_deleteWebhook_fails()
    {
        var binding = StoredTelegramBinding();
        _bindings.GetAsync(binding.Id).Returns(binding);
        _bindings.FindByBindingKeyAsync("qa-chat").Returns(binding);
        _webhook.DeleteWebhookAsync("123:token", Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("telegram down"));

        var updated = await CreateService().UpdateAsync(binding.Id, TelegramUpdate(enabled: false));

        updated.IsEnabled.ShouldBeFalse();
        await _bindings.Received(1).UpdateAsync(binding, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_disable_with_an_undecryptable_blob_still_saves()
    {
        var encryption = new ThrowingDecryptEncryption();
        var binding = StoredTelegramBinding(encryption);
        _bindings.GetAsync(binding.Id).Returns(binding);
        _bindings.FindByBindingKeyAsync("qa-chat").Returns(binding);

        var updated = await CreateService(encryption).UpdateAsync(binding.Id, TelegramUpdate(enabled: false));

        updated.IsEnabled.ShouldBeFalse();
        await _webhook.DidNotReceive().DeleteWebhookAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterWebhook_is_idempotent()
    {
        var binding = StoredTelegramBinding();
        _bindings.GetAsync(binding.Id).Returns(binding);

        var service = CreateService();
        var first = await service.RegisterWebhookAsync(binding.Id);
        var second = await service.RegisterWebhookAsync(binding.Id);

        first.WebhookUrlMissing.ShouldBeFalse();
        second.WebhookUrlMissing.ShouldBeFalse();
        await _webhook.Received(2).SetWebhookAsync(
            Arg.Is<TelegramWebhookSetupRequest>(request => request.BindingId == binding.Id && request.BotToken == "123:token"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterWebhook_reports_a_missing_url_without_failing()
    {
        var binding = StoredTelegramBinding();
        _bindings.GetAsync(binding.Id).Returns(binding);
        _webhook.SetWebhookAsync(Arg.Any<TelegramWebhookSetupRequest>(), Arg.Any<CancellationToken>())
            .Returns(TelegramWebhookSetupStatus.MissingWebhookUrl);

        var registered = await CreateService().RegisterWebhookAsync(binding.Id);

        registered.WebhookUrlMissing.ShouldBeTrue();
        registered.WebhookUrlInvalid.ShouldBeFalse();
    }

    [Fact]
    public async Task RegisterWebhook_reports_an_invalid_url()
    {
        var binding = StoredTelegramBinding();
        _bindings.GetAsync(binding.Id).Returns(binding);
        _webhook.SetWebhookAsync(Arg.Any<TelegramWebhookSetupRequest>(), Arg.Any<CancellationToken>())
            .Returns(TelegramWebhookSetupStatus.InvalidWebhookUrl);

        var registered = await CreateService().RegisterWebhookAsync(binding.Id);

        registered.WebhookUrlInvalid.ShouldBeTrue();
        registered.WebhookUrlMissing.ShouldBeFalse();
    }

    [Fact]
    public async Task Delete_removes_the_webhook_before_the_row()
    {
        var binding = StoredTelegramBinding();
        _bindings.GetAsync(binding.Id).Returns(binding);

        await CreateService().DeleteAsync(binding.Id);

        await _webhook.Received(1).DeleteWebhookAsync("123:token", Arg.Any<CancellationToken>());
        await _bindings.Received(1).DeleteAsync(binding.Id);
    }

    [Fact]
    public async Task Delete_still_removes_the_row_when_deleteWebhook_fails()
    {
        var binding = StoredTelegramBinding();
        _bindings.GetAsync(binding.Id).Returns(binding);
        _webhook.DeleteWebhookAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("telegram down"));

        await CreateService().DeleteAsync(binding.Id);

        await _bindings.Received(1).DeleteAsync(binding.Id);
    }

    private BotChannelBinding StoredTelegramBinding(IStringEncryptionService? encryption = null)
    {
        var binding = new BotChannelBinding(
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            BotChannelType.Telegram,
            BotPresentation.Chat,
            "qa-chat");
        binding.SetEncryptedSecretsBlob(BotChannelSecrets.Encrypt(encryption ?? _encryption, "hook", "123:token"));
        return binding;
    }

    private static CreateBotChannelBindingInput TelegramInput(bool enabled) => new()
    {
        BotDefinitionId = Guid.NewGuid(),
        BindingKey = "qa-chat",
        ChannelType = BotChannelType.Telegram,
        Presentation = BotPresentation.Chat,
        Secret = "hook",
        BotToken = "123:token",
        IsEnabled = enabled
    };

    private static UpdateBotChannelBindingInput TelegramUpdate(bool enabled) => new()
    {
        BindingKey = "qa-chat",
        ChannelType = BotChannelType.Telegram,
        Presentation = BotPresentation.Chat,
        IsEnabled = enabled
    };

    private BotChannelBindingAppService CreateService(IStringEncryptionService? encryption = null)
    {
        var service = new BotChannelBindingAppService(_bindings, _definitions, encryption ?? _encryption);
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<IFeatureChecker>().Returns(features);
        lazy.LazyGetRequiredService<IGuidGenerator>().Returns(SimpleGuidGenerator.Instance);
        lazy.LazyGetService<IGuidGenerator>(Arg.Any<IGuidGenerator>()).Returns(SimpleGuidGenerator.Instance);
        lazy.LazyGetRequiredService<ICurrentTenant>().Returns(Substitute.For<ICurrentTenant>());
        lazy.LazyGetService<ITelegramWebhookSetupService>().Returns(_webhook);
        service.LazyServiceProvider = lazy;
        return service;
    }

    private sealed class IdentityEncryption : IStringEncryptionService
    {
        public string? Encrypt(string? plainText, string? passPhrase = null, byte[]? salt = null) => plainText;

        public string? Decrypt(string? cipherText, string? passPhrase = null, byte[]? salt = null) => cipherText;
    }

    private sealed class ThrowingDecryptEncryption : IStringEncryptionService
    {
        public string? Encrypt(string? plainText, string? passPhrase = null, byte[]? salt = null) => plainText;

        public string? Decrypt(string? cipherText, string? passPhrase = null, byte[]? salt = null) =>
            throw new InvalidOperationException("cannot decrypt");
    }
}
