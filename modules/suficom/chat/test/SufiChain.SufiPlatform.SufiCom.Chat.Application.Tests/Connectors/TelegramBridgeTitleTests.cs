using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Integration;

public class TelegramBridgeTitleTests
{
    [Fact]
    public async Task A_group_title_becomes_the_console_conversation_title()
    {
        var tenantId = Guid.NewGuid();
        var connection = new TelegramConnection(
            Guid.NewGuid(),
            tenantId,
            "+10000000000",
            "Support",
            "Support",
            isEnabled: true);
        var repository = Substitute.For<ITelegramConnectionRepository>();
        repository.FindAsync(connection.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(connection);
        var tenant = new StackTenant();
        var ingestor = new RecordingIngestor(tenant);
        var service = new TelegramBridgeIntegrationService(
            repository,
            ingestor,
            Substitute.For<IFileStorageIntegrationService>(),
            tenant,
            NullLogger<TelegramBridgeIntegrationService>.Instance);

        await service.IngestAsync(new IngestTelegramBridgeInput
        {
            ConnectionId = connection.Id,
            ExternalThreadId = "-100555",
            ExternalMessageId = "42",
            Body = "hello from the group",
            Title = "Sufi QA Test Chat",
            ParticipantName = "Sara",
            ParticipantAddress = "-100555",
            AnonymousVisitorId = "9"
        });

        var input = ingestor.Inputs.ShouldHaveSingleItem();
        input.ConnectorName.ShouldBe(ChannelNames.TelegramUser);
        input.ConnectionId.ShouldBe(connection.Id);
        input.ExternalThreadId.ShouldBe("-100555");
        input.Title.ShouldBe("Sufi QA Test Chat");
        input.Body.ShouldBe("hello from the group");
        ingestor.TenantDuringIngest.ShouldBe(tenantId);
    }

    private sealed class RecordingIngestor : IChannelInboundMessageIngestor
    {
        private readonly ICurrentTenant _tenant;

        public RecordingIngestor(ICurrentTenant tenant) => _tenant = tenant;

        public List<IngestInboundChannelMessageInput> Inputs { get; } = new();

        public Guid? TenantDuringIngest { get; private set; }

        public Task<IngestInboundChannelMessageResult> IngestAsync(IngestInboundChannelMessageInput input)
        {
            Inputs.Add(input);
            TenantDuringIngest = _tenant.Id;
            return Task.FromResult(new IngestInboundChannelMessageResult
            {
                SessionId = Guid.NewGuid(),
                MessageId = Guid.NewGuid(),
                CreatedNewSession = true
            });
        }
    }

    private sealed class StackTenant : ICurrentTenant
    {
        private readonly Stack<(Guid? Id, string? Name)> _stack = new();

        public bool IsAvailable => Id.HasValue;

        public Guid? Id => _stack.Count == 0 ? null : _stack.Peek().Id;

        public string? Name => _stack.Count == 0 ? null : _stack.Peek().Name;

        public IDisposable Change(Guid? id, string? name = null)
        {
            _stack.Push((id, name));
            return new Popper(this);
        }

        private sealed class Popper : IDisposable
        {
            private readonly StackTenant _tenant;

            public Popper(StackTenant tenant) => _tenant = tenant;

            public void Dispose()
            {
                if (_tenant._stack.Count > 0)
                {
                    _tenant._stack.Pop();
                }
            }
        }
    }
}
