using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using System;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

public interface IContactOnboardingService
{
    Task<Contact> ResolveContactAsync(string invitationToken);

    Task<string> ResolveEmailAsync(string invitationToken, string userName, string? userProvidedEmail);

    Task<string> GetDefaultEmailDomainAsync();

    Task<string> GetAppNameAsync();

    Task SendCredentialsAsync(string phone, string userName, string password);

    Task TransferSessionToUserAsync(string invitationToken, Guid sessionId, Guid userId);

    Task RevokeInvitationTokenAsync(string invitationToken);
}
