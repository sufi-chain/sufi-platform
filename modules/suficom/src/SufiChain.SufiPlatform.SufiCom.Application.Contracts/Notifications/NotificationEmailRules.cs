using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Email is optional unless the Email channel is selected.
/// </summary>
public static class NotificationEmailRules
{
    public const string RequiredKey = "Notification:EmailRequired";
    public const string InvalidKey = "Notification:EmailInvalid";

    public static IEnumerable<ValidationResult> Validate(SendNotificationInput input, Func<string, string> localize)
    {
        if (input == null || !input.Channels.HasFlag(NotificationChannels.Email))
        {
            yield break;
        }

        var recipients = input.Recipients ?? new List<NotificationRecipientInput>();
        var anyValid = false;
        var anyInvalid = false;
        for (var index = 0; index < recipients.Count; index++)
        {
            var email = recipients[index].Email?.Trim();
            if (string.IsNullOrEmpty(email))
            {
                continue;
            }

            if (!new EmailAddressAttribute().IsValid(email))
            {
                anyInvalid = true;
                yield return new ValidationResult(
                    localize(InvalidKey),
                    new[] { $"{nameof(SendNotificationInput.Recipients)}[{index}].{nameof(NotificationRecipientInput.Email)}" });
                continue;
            }

            anyValid = true;
        }

        if (!anyValid && !anyInvalid)
        {
            yield return new ValidationResult(
                localize(RequiredKey),
                new[] { nameof(SendNotificationInput.Recipients) });
        }
    }
}
