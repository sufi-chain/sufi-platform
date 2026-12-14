namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Unread inbox rows belong to the signed-in user's own tenant side.
/// A host admin stays on the host side when a page switches the ambient tenant.
/// </summary>
public static class InboxUserTenantScope
{
    public static Guid? ForSignedInUser(Guid? signedInUserTenantId) => signedInUserTenantId;
}
