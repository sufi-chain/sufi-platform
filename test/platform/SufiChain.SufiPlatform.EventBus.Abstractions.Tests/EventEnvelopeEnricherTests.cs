using System.Diagnostics;
using Shouldly;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.EventBus.Abstractions.Tests;

public class EventEnvelopeEnricherTests
{
    [Fact]
    public void Enrich_fills_missing_identity_tenant_source_and_time()
    {
        var tenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var now = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
        var enricher = new EventEnvelopeEnricher(
            new StubCurrentTenant(tenantId),
            new StubClock(now),
            new StubGuidGenerator(Guid.Parse("11111111-2222-3333-4444-555555555555")));
        var eto = new SampleEto();

        enricher.Enrich(eto, "CMS", "page-1");

        eto.Id.ShouldBe(Guid.Parse("11111111-2222-3333-4444-555555555555"));
        eto.TenantId.ShouldBe(tenantId);
        eto.OccurredAt.ShouldBe(now);
        eto.Source.ShouldBe("CMS");
        eto.SourceId.ShouldBe("page-1");
    }

    [Fact]
    public void Enrich_preserves_explicit_envelope_values()
    {
        var enricher = new EventEnvelopeEnricher(
            new StubCurrentTenant(null),
            new StubClock(DateTime.UtcNow),
            new StubGuidGenerator(Guid.NewGuid()));
        var explicitId = Guid.Parse("99999999-8888-7777-6666-555555555555");
        var occurredAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var eto = new SampleEto
        {
            Id = explicitId,
            TenantId = null,
            OccurredAt = occurredAt,
            Source = "Finance",
            SourceId = "invoice-9",
            CorrelationId = "corr",
            CausationId = "cause"
        };

        enricher.Enrich(eto, "CMS", "page-1");

        eto.Id.ShouldBe(explicitId);
        eto.TenantId.ShouldBeNull();
        eto.OccurredAt.ShouldBe(occurredAt);
        eto.Source.ShouldBe("Finance");
        eto.SourceId.ShouldBe("invoice-9");
        eto.CorrelationId.ShouldBe("corr");
        eto.CausationId.ShouldBe("cause");
    }

    [Fact]
    public void Enrich_copies_the_current_activity_trace()
    {
        using var activity = new Activity("event-publish").Start();
        var enricher = new EventEnvelopeEnricher(
            new StubCurrentTenant(null),
            new StubClock(DateTime.UtcNow),
            new StubGuidGenerator(Guid.NewGuid()));
        var eto = new SampleEto();

        enricher.Enrich(eto, "CMS", "page-1");

        eto.TraceParent.ShouldBe(activity.Id);
        eto.CorrelationId.ShouldBe(activity.TraceId.ToString());
    }

    private sealed class SampleEto : SufiIntegrationEto
    {
    }
}
