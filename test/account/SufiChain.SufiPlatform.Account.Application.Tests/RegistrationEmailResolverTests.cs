using Shouldly;
using SufiChain.SufiPlatform.Account;
using Xunit;

namespace SufiChain.SufiPlatform.Account.Application.Tests;

public class RegistrationEmailResolverTests
{
    [Fact]
    public void Empty_email_assigns_the_sufichain_mailbox()
    {
        RegistrationEmailResolver.TryResolve("shop.owner", null, out var email, out var error).ShouldBeTrue();
        error.ShouldBeNull();
        email.ShouldBe("shop.owner@sufichain.com");
    }

    [Fact]
    public void Typed_email_stays_the_account_email()
    {
        RegistrationEmailResolver.TryResolve("shop.owner", "owner@example.com", out var email, out var error).ShouldBeTrue();
        error.ShouldBeNull();
        email.ShouldBe("owner@example.com");
    }

    [Fact]
    public void Mailbox_username_rejects_spaces()
    {
        RegistrationEmailResolver.TryResolve("shop owner", "", out _, out var error).ShouldBeFalse();
        error.ShouldBe("InvalidMailboxUserName");
    }

    [Fact]
    public void Empty_email_is_accepted_by_the_register_form()
    {
        RegisterFormCheck.Error(null, "secret", "secret").ShouldBeNull();
        RegisterFormCheck.Error("", "secret", "secret").ShouldBeNull();
    }
}
