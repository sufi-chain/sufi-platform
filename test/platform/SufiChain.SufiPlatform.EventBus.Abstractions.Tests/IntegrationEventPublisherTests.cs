using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus.Distributed;
using Xunit;

namespace SufiChain.SufiPlatform.EventBus.Abstractions.Tests;

public class IntegrationEventPublisherTests
{
    [Fact]
    public async Task Publish_enriches_then_forwards_to_the_distributed_bus()
    {
        var bus = Substitute.For<IDistributedEventBus>();
        var enricher = Substitute.For<IEventEnvelopeEnricher>();
        var publisher = new IntegrationEventPublisher(bus, enricher);
        var eto = new SampleEto();

        await publisher.PublishAsync(eto, "CMS", "page-1");

        enricher.Received(1).Enrich(eto, "CMS", "page-1");
        await bus.Received(1).PublishAsync(eto);
    }

    [Fact]
    public async Task Publish_rejects_a_blank_source()
    {
        var publisher = new IntegrationEventPublisher(
            Substitute.For<IDistributedEventBus>(),
            Substitute.For<IEventEnvelopeEnricher>());

        await Should.ThrowAsync<ArgumentException>(() =>
            publisher.PublishAsync(new SampleEto(), " ", "page-1"));
    }

    private sealed class SampleEto : SufiIntegrationEto
    {
    }
}
