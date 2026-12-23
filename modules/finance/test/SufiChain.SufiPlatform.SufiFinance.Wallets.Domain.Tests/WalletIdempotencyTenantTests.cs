using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Domain.Tests;

public class WalletIdempotencyTenantTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly DateTime Now = new(2026, 12, 23, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Credit_and_reserve_stamp_the_wallet_tenant_on_idempotent_children()
    {
        var wallet = new Wallet(
            Guid.NewGuid(),
            TenantId,
            "User",
            "owner-1",
            "IRR",
            Guid.NewGuid(),
            Now);

        var entry = wallet.Credit(
            Guid.NewGuid(),
            100m,
            "Seed",
            "seed-1",
            "credit-1",
            Now,
            null,
            Guid.NewGuid());
        var reservation = wallet.Reserve(
            Guid.NewGuid(),
            25m,
            "Hold",
            "hold-1",
            "reserve-1",
            Now,
            Now.AddHours(1),
            Guid.NewGuid());

        entry.TenantId.ShouldBe(TenantId);
        reservation.TenantId.ShouldBe(TenantId);
        entry.IdempotencyKey.ShouldBe("credit-1");
        reservation.IdempotencyKey.ShouldBe("reserve-1");
    }
}
