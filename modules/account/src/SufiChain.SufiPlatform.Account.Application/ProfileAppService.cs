using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.ObjectExtending;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.Account;

[Authorize]
public class ProfileAppService : SufiApplicationService, IProfileAppService
{
    protected IdentityUserManager UserManager { get; }
    protected IOptions<IdentityOptions> IdentityOptions { get; }

    protected IdentityUserStore UserStore { get; }

    public ProfileAppService(
        IdentityUserManager userManager,
        IdentityUserStore userStore,
        IOptions<IdentityOptions> identityOptions)
    {
        UserManager = userManager;
        UserStore = userStore;
        IdentityOptions = identityOptions;
    }

    public virtual async Task<ProfileDto> GetAsync()
    {
        var currentUser = await UserManager.GetByIdAsync(CurrentUser.GetId());

        return MapToProfileDto(currentUser);
    }

    public virtual async Task<ProfileDto> UpdateAsync(UpdateProfileDto input)
    {
        input.UserName = input.UserName?.Trim();
        input.Email = input.Email?.Trim();
        input.Name = ProfileUpdateRules.NormalizeOptionalText(input.Name);
        input.Surname = ProfileUpdateRules.NormalizeOptionalText(input.Surname);
        input.PhoneNumber = ProfileUpdateRules.NormalizePhone(input.PhoneNumber);
        ProfileUpdateRules.EnsurePhoneFits(input.PhoneNumber);

        await IdentityOptions.SetAsync();

        var user = await UserManager.GetByIdAsync(CurrentUser.GetId());

        user.SetConcurrencyStampIfNotNull(input.ConcurrencyStamp);

        // Each UserManager.Set* call updates the user. With AutoSaveChanges those updates
        // persist one at a time and the later save fails optimistic concurrency after the
        // first field has already been written. SetPhoneNumberAsync also rotates the
        // security stamp, so an unchanged number must not call it.
        var previousAutoSave = UserStore.AutoSaveChanges;
        UserStore.AutoSaveChanges = false;
        try
        {
            if (!string.Equals(user.UserName, input.UserName, StringComparison.InvariantCultureIgnoreCase))
            {
                (await UserManager.SetUserNameAsync(user, input.UserName)).CheckErrors();
            }

            if (!string.Equals(user.Email, input.Email, StringComparison.InvariantCultureIgnoreCase))
            {
                (await UserManager.SetEmailAsync(user, input.Email)).CheckErrors();
            }

            if (!ProfileUpdateRules.SamePhone(user.PhoneNumber, input.PhoneNumber))
            {
                (await UserManager.SetPhoneNumberAsync(user, input.PhoneNumber)).CheckErrors();
            }

            user.Name = input.Name;
            user.Surname = input.Surname;

            try
            {
                input.MapExtraPropertiesTo(user);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Profile extra properties were not copied before save.");
            }

            (await UserManager.UpdateAsync(user)).CheckErrors();
            await CurrentUnitOfWork.SaveChangesAsync();
            return MapSavedProfile(user);
        }
        catch (Exception)
        {
            // The write can land and a later concurrency or mapping failure still throws.
            // If the stored user already matches the form, the save succeeded.
            try
            {
                var saved = await UserManager.GetByIdAsync(CurrentUser.GetId());
                if (MatchesSubmittedProfile(saved, input))
                {
                    return MapSavedProfile(saved);
                }
            }
            catch (Exception reloadEx)
            {
                Logger.LogWarning(reloadEx, "Profile save failed and the stored profile could not be reloaded.");
            }

            throw;
        }
        finally
        {
            UserStore.AutoSaveChanges = previousAutoSave;
        }
    }

    public virtual async Task ChangePasswordAsync(ChangePasswordInput input)
    {
        await IdentityOptions.SetAsync();

        var currentUser = await UserManager.GetByIdAsync(CurrentUser.GetId());

        if (currentUser.IsExternal)
        {
            throw new BusinessException(AccountErrorCodes.ExternalUserCannotChangePassword);
        }

        if (currentUser.PasswordHash == null)
        {
            (await UserManager.AddPasswordAsync(currentUser, input.NewPassword)).CheckErrors();
            return;
        }

        (await UserManager.ChangePasswordAsync(currentUser, input.CurrentPassword, input.NewPassword)).CheckErrors();
    }

    protected virtual ProfileDto MapToProfileDto(IdentityUser user)
    {
        var dto = new ProfileDto
        {
            UserName = user.UserName,
            Email = user.Email,
            Name = user.Name,
            Surname = user.Surname,
            PhoneNumber = user.PhoneNumber,
            IsExternal = user.IsExternal,
            HasPassword = !string.IsNullOrWhiteSpace(user.PasswordHash),
            EmailConfirmed = user.EmailConfirmed,
            ConcurrencyStamp = user.ConcurrencyStamp
        };

        user.MapExtraPropertiesTo(dto);

        return dto;
    }

    private ProfileDto MapSavedProfile(IdentityUser user)
    {
        try
        {
            return MapToProfileDto(user);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Saved profile extra properties could not be copied onto the response.");
            return new ProfileDto
            {
                UserName = user.UserName,
                Email = user.Email,
                Name = user.Name,
                Surname = user.Surname,
                PhoneNumber = user.PhoneNumber,
                IsExternal = user.IsExternal,
                HasPassword = !string.IsNullOrWhiteSpace(user.PasswordHash),
                EmailConfirmed = user.EmailConfirmed,
                ConcurrencyStamp = user.ConcurrencyStamp
            };
        }
    }

    private static bool MatchesSubmittedProfile(IdentityUser user, UpdateProfileDto input)
    {
        return string.Equals(user.UserName, input.UserName, StringComparison.OrdinalIgnoreCase)
               && string.Equals(user.Email, input.Email, StringComparison.OrdinalIgnoreCase)
               && string.Equals(user.Name, input.Name, StringComparison.Ordinal)
               && string.Equals(user.Surname, input.Surname, StringComparison.Ordinal)
               && ProfileUpdateRules.SamePhone(user.PhoneNumber, input.PhoneNumber);
    }
}
