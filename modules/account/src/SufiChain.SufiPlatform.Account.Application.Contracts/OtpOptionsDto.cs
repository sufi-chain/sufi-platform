using System.Collections.Generic;

namespace SufiChain.SufiPlatform.Account;

public class OtpOptionsDto
{
    public bool IsEnabled { get; set; }

    public bool AllowLogin { get; set; }

    public bool AllowRegistration { get; set; }

    public bool PhoneFirstSignIn { get; set; }

    public VerificationDeliveryChannel DefaultChannel { get; set; }

    public IReadOnlyList<VerificationDeliveryChannel> AvailableChannels { get; set; } =
        new List<VerificationDeliveryChannel>();
}
