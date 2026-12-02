using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Options;

namespace SufiChain.SufiPlatform.Identity;

public class IdentityUserAppService : SufiApplicationService, IIdentityUserAppService
{
    protected IIdentityUserRepository UserRepository { get; }
    protected IIdentityRoleRepository RoleRepository { get; }
    protected IdentityUserManager UserManager { get; }
    protected IdentityUserStore UserStore { get; }

    public IdentityUserAppService(
        IIdentityUserRepository userRepository,
        IIdentityRoleRepository roleRepository,
        IdentityUserManager userManager,
        IdentityUserStore userStore)
    {
        UserRepository = userRepository;
        RoleRepository = roleRepository;
        UserManager = userManager;
        UserStore = userStore;
    }

    [Authorize(IdentityPermissions.Users.Default)]
    public virtual async Task<IdentityUserDto> GetAsync(Guid id)
    {
        return MapToDto(await UserRepository.GetAsync(id));
    }

    [Authorize(IdentityPermissions.Users.Default)]
    public virtual async Task<PagedResultDto<IdentityUserDto>> GetListAsync(GetIdentityUsersInput input)
    {
        var count = await UserRepository.GetCountAsync(filter: input.Filter);
        var users = await UserRepository.GetListAsync(
            sorting: input.Sorting,
            maxResultCount: input.MaxResultCount,
            skipCount: input.SkipCount,
            filter: input.Filter);

        return new PagedResultDto<IdentityUserDto>(count, users.Select(MapToDto).ToList());
    }

    [Authorize(IdentityPermissions.Users.Create)]
    public virtual async Task<IdentityUserDto> CreateAsync(IdentityUserCreateDto input)
    {
        await LazyServiceProvider.LazyGetRequiredService<IOptions<IdentityOptions>>().SetAsync();

        var user = new IdentityUser(GuidGenerator.Create(), input.UserName, input.Email, CurrentTenant.Id)
        {
            Name = input.Name,
            Surname = input.Surname
        };
        user.SetIsActive(input.IsActive);

        // Insert first. Password hashing rotates the security stamp in memory and must not
        // save here: an UPDATE before the row exists is AbpDbConcurrencyException (QA V300,
        // the same failure as tenant admin seeding). Phone, lockout, and roles each call
        // UpdateAsync. One save after those writes keeps a single concurrency stamp.
        var result = await UserManager.CreateAsync(user, input.Password, validatePassword: true);
        result.CheckErrors();

        var previousAutoSave = UserStore.AutoSaveChanges;
        UserStore.AutoSaveChanges = false;
        try
        {
            (await UserManager.SetPhoneNumberAsync(user, input.PhoneNumber)).CheckErrors();
            (await UserManager.SetLockoutEnabledAsync(user, input.LockoutEnabled)).CheckErrors();

            if (input.RoleNames?.Any() == true)
            {
                (await UserManager.SetRolesAsync(user, input.RoleNames)).CheckErrors();
            }

            (await UserManager.UpdateAsync(user)).CheckErrors();
            await CurrentUnitOfWork.SaveChangesAsync();
        }
        finally
        {
            UserStore.AutoSaveChanges = previousAutoSave;
        }

        return MapToDto(user);
    }

    [Authorize(IdentityPermissions.Users.Update)]
    public virtual async Task<IdentityUserDto> UpdateAsync(Guid id, IdentityUserUpdateDto input)
    {
        await LazyServiceProvider.LazyGetRequiredService<IOptions<IdentityOptions>>().SetAsync();

        var user = await UserManager.GetByIdAsync(id);
        user.ConcurrencyStamp = input.ConcurrencyStamp;

        var previousAutoSave = UserStore.AutoSaveChanges;
        UserStore.AutoSaveChanges = false;
        try
        {
            await UserManager.SetUserNameAsync(user, input.UserName);
            await UserManager.SetEmailAsync(user, input.Email);
            await UserManager.SetPhoneNumberAsync(user, input.PhoneNumber);
            await UserManager.SetLockoutEnabledAsync(user, input.LockoutEnabled);
            user.Name = input.Name;
            user.Surname = input.Surname;
            user.SetIsActive(input.IsActive);

            if (!string.IsNullOrWhiteSpace(input.Password))
            {
                var token = await UserManager.GeneratePasswordResetTokenAsync(user);
                var passwordResult = await UserManager.ResetPasswordAsync(user, token, input.Password);
                passwordResult.CheckErrors();
            }

            var result = await UserManager.UpdateAsync(user);
            result.CheckErrors();

            await CurrentUnitOfWork.SaveChangesAsync();
        }
        finally
        {
            UserStore.AutoSaveChanges = previousAutoSave;
        }

        if (input.RoleNames != null)
        {
            var roleResult = await UserManager.SetRolesAsync(user, input.RoleNames);
            roleResult.CheckErrors();
        }

        return MapToDto(user);
    }

    [Authorize(IdentityPermissions.Users.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var user = await UserManager.GetByIdAsync(id);
        var result = await UserManager.DeleteAsync(user);
        result.CheckErrors();
    }

    [Authorize(IdentityPermissions.Users.Default)]
    public virtual async Task<ListResultDto<IdentityRoleDto>> GetRolesAsync(Guid id)
    {
        var roles = await UserRepository.GetRolesAsync(id);
        return new ListResultDto<IdentityRoleDto>(roles.Select(MapRoleToDto).ToList());
    }

    [Authorize(IdentityPermissions.Users.Default)]
    public virtual async Task<ListResultDto<IdentityRoleDto>> GetAssignableRolesAsync()
    {
        var roles = await RoleRepository.GetListAsync();
        return new ListResultDto<IdentityRoleDto>(roles.Select(MapRoleToDto).ToList());
    }

    [Authorize(IdentityPermissions.Users.Update)]
    public virtual async Task UpdateRolesAsync(Guid id, IdentityUserUpdateRolesDto input)
    {
        var user = await UserManager.GetByIdAsync(id);
        var result = await UserManager.SetRolesAsync(user, input.RoleNames);
        result.CheckErrors();
    }

    [Authorize(IdentityPermissions.Users.Default)]
    public virtual async Task<IdentityUserDto> FindByUsernameAsync(string userName)
    {
        var user = await UserRepository.FindByNormalizedUserNameAsync(userName.ToUpperInvariant());
        if (user == null)
        {
            throw new EntityNotFoundException(typeof(IdentityUser), userName);
        }

        return MapToDto(user);
    }

    [Authorize(IdentityPermissions.Users.Default)]
    public virtual async Task<IdentityUserDto> FindByEmailAsync(string email)
    {
        var user = await UserRepository.FindByNormalizedEmailAsync(email.ToUpperInvariant());
        if (user == null)
        {
            throw new EntityNotFoundException(typeof(IdentityUser), email);
        }

        return MapToDto(user);
    }

    protected virtual IdentityUserDto MapToDto(IdentityUser user)
    {
        return new IdentityUserDto
        {
            Id = user.Id,
            TenantId = user.TenantId,
            UserName = user.UserName,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumber = user.PhoneNumber,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            IsActive = user.IsActive,
            LockoutEnabled = user.LockoutEnabled,
            AccessFailedCount = user.AccessFailedCount,
            LockoutEnd = user.LockoutEnd,
            ConcurrencyStamp = user.ConcurrencyStamp,
            EntityVersion = user.EntityVersion,
            LastPasswordChangeTime = user.LastPasswordChangeTime
        };
    }

    protected virtual IdentityRoleDto MapRoleToDto(IdentityRole role)
    {
        return new IdentityRoleDto
        {
            Id = role.Id,
            Name = role.Name,
            IsDefault = role.IsDefault,
            IsStatic = role.IsStatic,
            IsPublic = role.IsPublic,
            ConcurrencyStamp = role.ConcurrencyStamp,
            CreationTime = role.CreationTime
        };
    }
}
