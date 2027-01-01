using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Identity;

public class IdentityPhoneConfirmationSignInTests
{
    [Fact]
    public void Phoneless_admin_is_exempt_from_phone_confirmation_sign_in()
    {
        var admin = new IdentityUser(Guid.NewGuid(), "admin", "admin@example.com");

        IdentityPhoneConfirmationRules.IsExemptFromPhoneConfirmationSignIn(admin, isInAdminRole: true)
            .ShouldBeTrue();
    }

    [Fact]
    public void Admin_with_an_unconfirmed_phone_still_needs_confirmation()
    {
        var admin = new IdentityUser(Guid.NewGuid(), "admin", "admin@example.com");
        admin.SetPhoneNumber("+989121234567", confirmed: false);

        IdentityPhoneConfirmationRules.IsExemptFromPhoneConfirmationSignIn(admin, isInAdminRole: true)
            .ShouldBeFalse();
    }

    [Fact]
    public void Regular_user_without_a_phone_is_not_exempt()
    {
        var user = new IdentityUser(Guid.NewGuid(), "member", "member@example.com");

        IdentityPhoneConfirmationRules.IsExemptFromPhoneConfirmationSignIn(user, isInAdminRole: false)
            .ShouldBeFalse();
    }

    [Fact]
    public void Seeded_admin_with_an_empty_phone_can_be_marked_confirmed()
    {
        var admin = new IdentityUser(Guid.NewGuid(), "admin", "admin@example.com");
        admin.SetPhoneNumber(null, confirmed: true);
        admin.PhoneNumberConfirmed.ShouldBeFalse();

        admin.SetPhoneNumberConfirmed(true);

        admin.PhoneNumber.ShouldBeNull();
        admin.PhoneNumberConfirmed.ShouldBeTrue();
    }

    [Fact]
    public void Data_seeder_confirms_a_phoneless_admin()
    {
        var seeder = File.ReadAllText(Path.Combine(
            PlatformRoot().FullName,
            "modules/identity/src/SufiChain.SufiPlatform.Identity.Domain/IdentityDataSeeder.cs"));

        seeder.ShouldContain("SetPhoneNumberConfirmed(true)");
        seeder.ShouldContain("PhoneNumber.IsNullOrWhiteSpace()");
    }

    private static DirectoryInfo PlatformRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "identity")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return dir;
    }
}
