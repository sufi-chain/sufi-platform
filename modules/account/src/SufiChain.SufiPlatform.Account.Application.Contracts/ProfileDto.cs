using Volo.Abp.Domain.Entities;
using Volo.Abp.ObjectExtending;

namespace SufiChain.SufiPlatform.Account;

public class ProfileDto : ExtensibleObject, IHasConcurrencyStamp
{
    public string UserName { get; set; }

    public string Email { get; set; }

    public string? Name { get; set; }

    public string? Surname { get; set; }

    [OptionalPhone]
    public string? PhoneNumber { get; set; }

    public bool IsExternal { get; set; }

    public bool HasPassword { get; set; }

    public bool EmailConfirmed { get; set; }

    public string ConcurrencyStamp { get; set; }
}
