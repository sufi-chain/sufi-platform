using SufiChain.SufiPlatform.Authorization.Permissions;
using SufiChain.SufiPlatform.SufiForms.Localization;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiForms.Permissions;

public class SufiFormsPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(SufiFormsPermissions.GroupName, L("Permission:SufiForms"));

        var forms = group.AddPermission(SufiFormsPermissions.Forms.Default, L("Permission:SufiForms.Forms"));
        forms.AddChild(SufiFormsPermissions.Forms.Create, L("Permission:SufiForms.Forms.Create"));
        forms.AddChild(SufiFormsPermissions.Forms.Edit, L("Permission:SufiForms.Forms.Edit"));
        forms.AddChild(SufiFormsPermissions.Forms.Delete, L("Permission:SufiForms.Forms.Delete"));
        forms.AddChild(SufiFormsPermissions.Forms.Publish, L("Permission:SufiForms.Forms.Publish"));

        var records = group.AddPermission(SufiFormsPermissions.Records.Default, L("Permission:SufiForms.Records"));
        records.AddChild(SufiFormsPermissions.Records.Create, L("Permission:SufiForms.Records.Create"));
        records.AddChild(SufiFormsPermissions.Records.Edit, L("Permission:SufiForms.Records.Edit"));
        records.AddChild(SufiFormsPermissions.Records.Delete, L("Permission:SufiForms.Records.Delete"));
        records.AddChild(SufiFormsPermissions.Records.Export, L("Permission:SufiForms.Records.Export"));
        records.AddChild(SufiFormsPermissions.Records.Import, L("Permission:SufiForms.Records.Import"));

        group.AddPermission(SufiFormsPermissions.Settings.Manage, L("Permission:SufiForms.Settings"));
    }

    private static LocalizableString L(string name) =>
        LocalizableString.Create<SufiFormsResource>(name);
}
