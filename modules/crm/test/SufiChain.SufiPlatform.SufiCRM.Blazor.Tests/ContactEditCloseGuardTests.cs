using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Blazor.Tests;

public class ContactEditCloseGuardTests
{
    [Fact]
    public async Task CleanClose_Closes()
    {
        var guard = Opened();
        var asked = false;

        var closed = await guard.TryCloseAsync(ContactEditCloseGuard.Snapshot(new CreateUpdateContactDto()), () =>
        {
            asked = true;
            return Task.FromResult(false);
        }, saved: false);

        closed.ShouldBeTrue();
        asked.ShouldBeFalse();
    }

    [Fact]
    public async Task DirtyClose_No_StaysOpen()
    {
        var guard = Opened();
        var model = new CreateUpdateContactDto { DisplayName = "Ada" };

        var closed = await guard.TryCloseAsync(ContactEditCloseGuard.Snapshot(model), () => Task.FromResult(false), saved: false);

        closed.ShouldBeFalse();
    }

    [Fact]
    public async Task DirtyClose_Yes_Closes()
    {
        var guard = Opened();
        var model = new CreateUpdateContactDto { DisplayName = "Ada", Latitude = 35.7, Longitude = 51.4, LocationLabel = "Tehran" };

        var closed = await guard.TryCloseAsync(ContactEditCloseGuard.Snapshot(model), () => Task.FromResult(true), saved: false);

        closed.ShouldBeTrue();
        guard.IsDirty(ContactEditCloseGuard.Snapshot(model)).ShouldBeTrue();
    }

    [Fact]
    public async Task Save_ClosesWithoutAsking()
    {
        var guard = Opened();
        var asked = false;
        var model = new CreateUpdateContactDto { DisplayName = "Ada" };

        var closed = await guard.TryCloseAsync(ContactEditCloseGuard.Snapshot(model), () =>
        {
            asked = true;
            return Task.FromResult(false);
        }, saved: true);

        closed.ShouldBeTrue();
        asked.ShouldBeFalse();
    }

    private static ContactEditCloseGuard Opened()
    {
        var guard = new ContactEditCloseGuard();
        guard.Capture(ContactEditCloseGuard.Snapshot(new CreateUpdateContactDto()));
        return guard;
    }
}
