using Microsoft.AspNetCore.Identity;
using SufiChain.SufiPlatform.Account.Blazor;
using SufiChain.SufiPlatform.Account.Blazor.Pages;
using SufiChain.SufiPlatform.Identity;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Account.Application.Tests;

public class Prf02Acc07AccountFormTests
{
    [Fact]
    public void PasswordMismatch_MapsToCurrentPassword()
    {
        var result = IdentityResult.Failed(new IdentityError { Code = "PasswordMismatch", Description = "Incorrect." });
        var exception = new AbpIdentityResultException(result);
        AccountIdentityErrorMap.IsCurrentPasswordMismatch(exception).ShouldBeTrue();
    }

    [Fact]
    public void IdentityCodes_MapToRegisterFields()
    {
        AccountIdentityErrorMap.FieldFor("DuplicateUserName").ShouldBe("UserName");
        AccountIdentityErrorMap.FieldFor("InvalidEmail").ShouldBe("Email");
        AccountIdentityErrorMap.FieldFor("PasswordTooShort").ShouldBe("Password");
        AccountIdentityErrorMap.FieldFor("ConcurrencyFailure").ShouldBe("Form");
    }

    [Fact]
    public void Register_ShortPassword_HasLengthError()
    {
        RegisterFormCheck.PasswordLengthError("ab", 6).ShouldBe("IdentityError:PasswordTooShort");
        RegisterFormCheck.PasswordLengthError("abcdef", 6).ShouldBeNull();
    }

    [Fact]
    public void ResetForm_ReadsAutofilledDomValues()
    {
        var input = new ResetPassword.ResetPasswordInputModel();
        ResetPassword.ApplyDomValues(input, "Secret1!", "Secret1!");
        input.Password.ShouldBe("Secret1!");
        input.ConfirmPassword.ShouldBe("Secret1!");
    }

    [Fact]
    public void ResetForm_KeepsBoundValuesOverDom()
    {
        var input = new ResetPassword.ResetPasswordInputModel
        {
            Password = "Bound",
            ConfirmPassword = "Bound"
        };
        ResetPassword.ApplyDomValues(input, "Dom", "Dom");
        input.Password.ShouldBe("Bound");
        input.ConfirmPassword.ShouldBe("Bound");
    }
}
