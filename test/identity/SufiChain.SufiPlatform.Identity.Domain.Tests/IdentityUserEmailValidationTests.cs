using System.ComponentModel.DataAnnotations;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Identity;

/// <summary>
/// QA V299: the admin user DTO accepts a plus-alias and does not use the raw email attribute.
/// </summary>
public class IdentityUserEmailValidationTests
{
    [Fact]
    public void CreateDto_AcceptsPlusAliasEmail()
    {
        var dto = new IdentityUserCreateDto
        {
            UserName = "ada",
            Email = "name+tag@gmail.com",
            Password = "Abc12!x"
        };

        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);

        valid.ShouldBeTrue(string.Join("; ", results.Select(result => result.ErrorMessage)));
        results.ShouldNotContain(result => result.MemberNames.Contains(nameof(IdentityUserCreateDto.Email)));
    }

    [Fact]
    public void Email_UsesSufiEmailAddress()
    {
        var attributes = typeof(IdentityUserCreateOrUpdateDtoBase)
            .GetProperty(nameof(IdentityUserCreateOrUpdateDtoBase.Email))!
            .GetCustomAttributes(inherit: true);

        attributes.ShouldContain(attribute => attribute.GetType().Name == "SufiEmailAddressAttribute");
        attributes.ShouldNotContain(attribute => attribute is EmailAddressAttribute);
    }
}
