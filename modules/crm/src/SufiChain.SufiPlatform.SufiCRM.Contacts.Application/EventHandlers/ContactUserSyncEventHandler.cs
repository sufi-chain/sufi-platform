using System.Threading.Tasks;
using SufiChain.SufiPlatform.Users;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.EventHandlers;

public class ContactUserSyncEventHandler :
    IDistributedEventHandler<UserEto>,
    ITransientDependency
{
    private readonly IContactRepository _contactRepository;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly ICurrentTenant _currentTenant;
    private readonly ISettingProvider _settingProvider;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;

    public ContactUserSyncEventHandler(
        IContactRepository contactRepository,
        IDistributedEventBus distributedEventBus,
        ICurrentTenant currentTenant,
        ISettingProvider settingProvider,
        IGuidGenerator guidGenerator,
        IClock clock)
    {
        _contactRepository = contactRepository;
        _distributedEventBus = distributedEventBus;
        _currentTenant = currentTenant;
        _settingProvider = settingProvider;
        _guidGenerator = guidGenerator;
        _clock = clock;
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(UserEto eventData)
    {
        if (!await _settingProvider.IsTrueAsync(ContactsSettingNames.UserSync.Enabled))
        {
            return;
        }

        using (_currentTenant.Change(eventData.TenantId))
        {
            var existing = await _contactRepository.FindByUserIdentityIdAsync(eventData.Id);
            if (existing != null)
            {
                if (existing.UserIdentityId != eventData.Id)
                {
                    existing.LinkUser(eventData.Id);
                    await _contactRepository.UpdateAsync(existing);
                }

                return;
            }

            var displayName = !string.IsNullOrWhiteSpace(eventData.Name) || !string.IsNullOrWhiteSpace(eventData.Surname)
                ? $"{eventData.Name} {eventData.Surname}".Trim()
                : eventData.UserName;

            var contact = new Contact(
                id: eventData.Id,
                tenantId: eventData.TenantId,
                displayName: displayName,
                firstName: eventData.Name,
                surname: eventData.Surname,
                email: eventData.Email,
                phoneNumber: eventData.PhoneNumber,
                userIdentityId: eventData.Id);

            await _contactRepository.InsertAsync(contact, autoSave: true);

            await _distributedEventBus.PublishAsync(new ContactCreatedEto
            {
                Id = _guidGenerator.Create(),
                TenantId = contact.TenantId,
                OccurredAt = _clock.Now,
                ContactId = contact.Id,
                DisplayName = contact.DisplayName,
                Email = contact.Email,
                PhoneNumber = contact.PhoneNumber
            });
        }
    }
}
