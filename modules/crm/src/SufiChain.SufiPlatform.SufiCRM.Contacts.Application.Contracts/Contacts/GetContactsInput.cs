using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// Filter and paging input for querying contacts.
/// </summary>
public class GetContactsInput : PagedAndSortedResultRequestDto
{
    /// <summary>
    /// Free-text keyword matched against display name, first name, surname, email and phone number.
    /// </summary>
    public string? Keyword { get; set; }

    /// <summary>
    /// When set, filters contacts by whether the invitation is currently active.
    /// </summary>
    public bool? HasInvitation { get; set; }

    /// <summary>
    /// When set, filters contacts by their onboarding completion state.
    /// </summary>
    public bool? IsOnboarded { get; set; }
}
