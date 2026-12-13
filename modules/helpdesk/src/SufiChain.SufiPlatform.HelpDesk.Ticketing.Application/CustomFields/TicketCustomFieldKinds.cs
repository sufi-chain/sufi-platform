using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;

public static class TicketCustomFieldKinds
{
    public static TicketCustomFieldValueKind From(FormFieldType type) => type switch
    {
        FormFieldType.Integer or FormFieldType.Year or FormFieldType.Decimal or FormFieldType.Percentage
            or FormFieldType.Slider or FormFieldType.Rating or FormFieldType.Progress or FormFieldType.Likert
            or FormFieldType.Currency or FormFieldType.Boolean or FormFieldType.Checkbox or FormFieldType.Switch
            or FormFieldType.Consent or FormFieldType.TriState => TicketCustomFieldValueKind.Numeric,
        FormFieldType.Date or FormFieldType.DateTime or FormFieldType.JalaliDate or FormFieldType.JalaliDateTime
            or FormFieldType.Time => TicketCustomFieldValueKind.Date,
        FormFieldType.UserLookup or FormFieldType.OrganizationUnitLookup or FormFieldType.RoleLookup
            or FormFieldType.EntityLookup or FormFieldType.FormRecordLookup or FormFieldType.Tag => TicketCustomFieldValueKind.Guid,
        _ => TicketCustomFieldValueKind.Text
    };

    public static bool AllowsMany(FormFieldType type) =>
        type is FormFieldType.Tags or FormFieldType.MultiSelect;
}
