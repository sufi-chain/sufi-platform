using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class BotChannelBindingResaveTests
{
    private readonly IBotChannelBindingRepository _bindings = Substitute.For<IBotChannelBindingRepository>();
    private readonly IBotDefinitionRepository _definitions = Substitute.For<IBotDefinitionRepository>();
    private readonly IStringEncryptionService _encryption = Substitute.For<IStringEncryptionService>();

    [Fact]
    public void BotChannelsPage_SecondSaveAfterEdit_DoesNotCreate()
    {
        var form = new BotChannelBindingForm();
        form.BeginEdit(Guid.NewGuid(), "qa-com37", BotChannelType.Chat, BotPresentation.Chat, enabled: true);
        form.Enabled = false;
        form.ShouldCreate.ShouldBeFalse();

        form.CompleteSave();

        form.ShouldCreate.ShouldBeTrue();
        form.Key.ShouldBeEmpty();
    }

    [Fact]
    public void BotChannelsPage_AfterSave_FormIsNewAndEmpty()
    {
        var form = new BotChannelBindingForm();
        form.BeginEdit(Guid.NewGuid(), "qa-com37", BotChannelType.Telegram, BotPresentation.Chat, enabled: false);
        form.Secret = "kept";
        form.CompleteSave();

        form.IsNew.ShouldBeTrue();
        form.Key.ShouldBeEmpty();
        form.Secret.ShouldBeEmpty();
        form.BotToken.ShouldBeEmpty();
        form.Enabled.ShouldBeTrue();
        form.Channel.ShouldBe(BotChannelType.Chat);
    }

    [Fact]
    public async Task UpdateBinding_DisableWithoutSecret_Succeeds()
    {
        var binding = NewBinding("qa-com37");
        binding.SetEncryptedSecretsBlob("blob");
        _bindings.GetAsync(binding.Id).Returns(binding);
        _bindings.FindByBindingKeyAsync("qa-com37").Returns(binding);
        var service = CreateService();

        var updated = await service.UpdateAsync(binding.Id, new UpdateBotChannelBindingInput
        {
            BindingKey = "qa-com37",
            ChannelType = BotChannelType.Chat,
            Presentation = BotPresentation.Chat,
            IsEnabled = false
        });

        updated.IsEnabled.ShouldBeFalse();
        binding.EncryptedSecretsBlob.ShouldBe("blob");
        _encryption.DidNotReceive().Decrypt(Arg.Any<string>());
    }

    [Fact]
    public async Task UpdateBinding_UndecryptableBlob_NoSecretChange_Succeeds()
    {
        var binding = NewBinding("qa-com37");
        binding.SetEncryptedSecretsBlob("not-a-real-blob");
        _encryption.Decrypt("not-a-real-blob").Returns(_ => throw new InvalidOperationException("cannot decrypt"));
        _bindings.GetAsync(binding.Id).Returns(binding);
        _bindings.FindByBindingKeyAsync("qa-com37").Returns(binding);
        var service = CreateService();

        var updated = await service.UpdateAsync(binding.Id, new UpdateBotChannelBindingInput
        {
            BindingKey = "qa-com37",
            ChannelType = BotChannelType.Chat,
            Presentation = BotPresentation.Chat,
            IsEnabled = true
        });

        updated.BindingKey.ShouldBe("qa-com37");
        _encryption.DidNotReceive().Decrypt(Arg.Any<string>());
    }

    [Fact]
    public async Task CreateBinding_DuplicateKey_ThrowsBusinessException()
    {
        var existing = NewBinding("qa-com37");
        _bindings.FindByBindingKeyAsync("qa-com37").Returns(existing);
        var service = CreateService();

        var exception = await Should.ThrowAsync<BusinessException>(() => service.CreateAsync(new CreateBotChannelBindingInput
        {
            BotDefinitionId = Guid.NewGuid(),
            BindingKey = "qa-com37",
            ChannelType = BotChannelType.Chat,
            Presentation = BotPresentation.Chat
        }));

        exception.Code.ShouldBe(ChatBotErrorCodes.DuplicateBindingKey);
        await _bindings.DidNotReceive().InsertAsync(Arg.Any<BotChannelBinding>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateBinding_RenameToExistingKey_ThrowsBusinessException()
    {
        var binding = NewBinding("qa-com37");
        var other = NewBinding("taken");
        _bindings.GetAsync(binding.Id).Returns(binding);
        _bindings.FindByBindingKeyAsync("taken").Returns(other);
        var service = CreateService();

        var exception = await Should.ThrowAsync<BusinessException>(() => service.UpdateAsync(binding.Id, new UpdateBotChannelBindingInput
        {
            BindingKey = "taken",
            ChannelType = BotChannelType.Chat,
            Presentation = BotPresentation.Chat,
            IsEnabled = true
        }));

        exception.Code.ShouldBe(ChatBotErrorCodes.DuplicateBindingKey);
        binding.BindingKey.ShouldBe("qa-com37");
    }

    [Fact]
    public void BindingKey_TooLong_IsABusinessException()
    {
        var binding = NewBinding("ok");
        var exception = Should.Throw<Volo.Abp.BusinessException>(() => binding.SetBindingKey(new string('k', 129)));
        exception.Code.ShouldBe(ChatBotErrorCodes.BindingValueTooLong);
    }

    private BotChannelBindingAppService CreateService()
    {
        var service = new BotChannelBindingAppService(_bindings, _definitions, _encryption);
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<IFeatureChecker>().Returns(features);
        lazy.LazyGetRequiredService<IGuidGenerator>().Returns(SimpleGuidGenerator.Instance);
        lazy.LazyGetService<IGuidGenerator>(Arg.Any<IGuidGenerator>()).Returns(SimpleGuidGenerator.Instance);
        var tenant = Substitute.For<ICurrentTenant>();
        lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
        service.LazyServiceProvider = lazy;
        return service;
    }

    private static BotChannelBinding NewBinding(string key) =>
        new(Guid.NewGuid(), null, Guid.NewGuid(), BotChannelType.Chat, BotPresentation.Chat, key);
}
