using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

public class CreateUpdateContactDto
{
    [StringLength(ContactsConsts.MaxDisplayNameLength)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(ContactsConsts.MaxFirstNameLength)]
    public string? FirstName { get; set; }

    [StringLength(ContactsConsts.MaxSurnameLength)]
    public string? Surname { get; set; }

    [StringLength(ContactsConsts.MaxEmailLength)]
    [EmailAddress]
    public string? Email { get; set; }

    [StringLength(ContactsConsts.MaxPhoneNumberLength)]
    public string? PhoneNumber { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    [StringLength(ContactsConsts.MaxLocationLabelLength)]
    public string? LocationLabel { get; set; }
}
