using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.EventBus.Abstractions.Tests;

internal sealed class StubCurrentTenant : ICurrentTenant
{
    public StubCurrentTenant(Guid? id)
    {
        Id = id;
    }

    public bool IsAvailable => Id.HasValue;

    public Guid? Id { get; }

    public string? Name => null;

    public IDisposable Change(Guid? id, string? name = null) => NullDisposable.Instance;

    private sealed class NullDisposable : IDisposable
    {
        public static readonly NullDisposable Instance = new();

        public void Dispose()
        {
        }
    }
}

internal sealed class StubClock : IClock
{
    public StubClock(DateTime now)
    {
        Now = now;
    }

    public DateTime Now { get; }

    public DateTimeKind Kind => DateTimeKind.Utc;

    public bool SupportsMultipleTimezone => true;

    public DateTime Normalize(DateTime dateTime) => dateTime;

    public DateTime ConvertToUserTime(DateTime utcDateTime) => utcDateTime;

    public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTimeOffset) => dateTimeOffset;

    public DateTime ConvertToUtc(DateTime dateTime) => dateTime;
}

internal sealed class StubGuidGenerator : IGuidGenerator
{
    private readonly Guid _value;

    public StubGuidGenerator(Guid value)
    {
        _value = value;
    }

    public Guid Create() => _value;
}
