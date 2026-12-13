using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.Authorization.Permissions;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Permissions;

public class SufiComPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(SufiComPermissions.GroupName, L("Permission:SufiCom"));

        var adminRootPermission = group.AddPermission(SufiComPermissions.Admin.Default, L("Permission:AdminRoot"));
        adminRootPermission.AddChild(SufiComPermissions.Admin.Settings.Manage, L("Permission:SufiCom.Settings"));

        var adminConfiguration = adminRootPermission.AddChild(SufiComPermissions.Admin.Configuration.Default, L("Permission:Admin.Configuration"));
        adminConfiguration.AddChild(SufiComPermissions.Admin.Configuration.View, L("Permission:Admin.Configuration.View"));
        adminConfiguration.AddChild(SufiComPermissions.Admin.Configuration.Manage, L("Permission:Admin.Configuration.Manage"));
        adminConfiguration.AddChild(SufiComPermissions.Admin.Configuration.Test, L("Permission:Admin.Configuration.Test"));

        var adminLogs = adminRootPermission.AddChild(SufiComPermissions.Admin.Logs.Default, L("Permission:Admin.Logs"));
        adminLogs.AddChild(SufiComPermissions.Admin.Logs.View, L("Permission:Admin.Logs.View"));
        adminLogs.AddChild(SufiComPermissions.Admin.Logs.ViewDetails, L("Permission:Admin.Logs.ViewDetails"));

        var adminTemplates = adminRootPermission.AddChild(SufiComPermissions.Admin.Templates.Default, L("Permission:Admin.Templates"));
        adminTemplates.AddChild(SufiComPermissions.Admin.Templates.Create, L("Permission:Admin.Templates.Create"));
        adminTemplates.AddChild(SufiComPermissions.Admin.Templates.Edit, L("Permission:Admin.Templates.Edit"));
        adminTemplates.AddChild(SufiComPermissions.Admin.Templates.Delete, L("Permission:Admin.Templates.Delete"));
        adminTemplates.AddChild(SufiComPermissions.Admin.Templates.ManageSystem, L("Permission:Admin.Templates.ManageSystem"));
        adminTemplates.AddChild(SufiComPermissions.Admin.Templates.UseAiHooshvare, L("Permission:Admin.Templates.UseAiHooshvare"));

        var adminNotifications = adminRootPermission.AddChild(SufiComPermissions.Admin.Notifications.Default, L("Permission:Admin.Notifications"));
        adminNotifications.AddChild(SufiComPermissions.Admin.Notifications.View, L("Permission:Admin.Notifications.View"));
        adminNotifications.AddChild(SufiComPermissions.Admin.Notifications.Send, L("Permission:Admin.Notifications.Send"));

        var adminChannels = adminRootPermission.AddChild(SufiComPermissions.Admin.Channels.Default, L("Permission:Admin.Channels"));
        adminChannels.AddChild(SufiComPermissions.Admin.Channels.Create, L("Permission:Admin.Channels.Create"));
        adminChannels.AddChild(SufiComPermissions.Admin.Channels.Edit, L("Permission:Admin.Channels.Edit"));
        adminChannels.AddChild(SufiComPermissions.Admin.Channels.Delete, L("Permission:Admin.Channels.Delete"));

        var adminTelegram = adminRootPermission.AddChild(SufiComPermissions.Admin.TelegramConnections.Default, L("Permission:Admin.TelegramConnections"));
        adminTelegram.AddChild(SufiComPermissions.Admin.TelegramConnections.View, L("Permission:Admin.TelegramConnections.View"));
        adminTelegram.AddChild(SufiComPermissions.Admin.TelegramConnections.Manage, L("Permission:Admin.TelegramConnections.Manage"));
        adminTelegram.AddChild(SufiComPermissions.Admin.TelegramConnections.Connect, L("Permission:Admin.TelegramConnections.Connect"));
        adminTelegram.AddChild(SufiComPermissions.Admin.TelegramConnections.Disconnect, L("Permission:Admin.TelegramConnections.Disconnect"));

        var inbox = group.AddPermission(SufiComPermissions.Inbox.Default, L("Permission:Inbox"));
        inbox.AddChild(SufiComPermissions.Inbox.Delete, L("Permission:Inbox.Delete"));
        inbox.AddChild(SufiComPermissions.Inbox.ManageAll, L("Permission:Inbox.ManageAll"));

        var tenantLogs = group.AddPermission(SufiComPermissions.Logs.Default, L("Permission:Logs"));
        tenantLogs.AddChild(SufiComPermissions.Logs.ViewDetails, L("Permission:Logs.ViewDetails"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SufiComResource>(name);
    }
}
