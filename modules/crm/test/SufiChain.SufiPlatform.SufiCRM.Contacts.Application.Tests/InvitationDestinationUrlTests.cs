using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

public class InvitationDestinationUrlTests
{
    [Fact]
    public void SendInvitation_DefaultRelativeTemplate_CreatesAbsoluteShortLinkDestination()
    {
        var destination = InvitationDestinationUrls.ToAbsolute(
            "/support/chat?embedToken=abc&invitation=tok",
            "https://tenant.example");

        destination.ShouldBe("https://tenant.example/support/chat?embedToken=abc&invitation=tok");
    }

    [Fact]
    public void SendInvitation_AbsoluteTemplate_Unchanged()
    {
        var absolute = "https://other.example/support/chat?invitation=tok";

        InvitationDestinationUrls.ToAbsolute(absolute, "https://tenant.example").ShouldBe(absolute);
    }

    [Fact]
    public void SendInvitation_NoPublicOrigin_ThrowsLocalizedCrmError()
    {
        var error = Should.Throw<BusinessException>(() =>
            InvitationDestinationUrls.ToAbsolute("/support/chat?invitation=tok", null));

        error.Code.ShouldBe(ContactsErrorCodes.InvitationPublicOriginMissing);
    }

    [Fact]
    public void SaveSettings_ProtocolRelativeTemplate_Rejected()
    {
        var error = Should.Throw<BusinessException>(() =>
            InvitationDestinationUrls.EnsureValidTemplate("//evil.example/{InvitationToken}"));

        error.Code.ShouldBe(ContactsErrorCodes.InvitationDestinationInvalid);
    }

    [Fact]
    public void SaveSettings_TemplateWithoutInvitationToken_Rejected()
    {
        var error = Should.Throw<BusinessException>(() =>
            InvitationDestinationUrls.EnsureValidTemplate("/support/chat"));

        error.Code.ShouldBe(ContactsErrorCodes.InvitationTemplateMissingToken);
    }
}
