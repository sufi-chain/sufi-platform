using System.Text.Json;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Maintains the <see cref="FormRecordIndex"/> projection for indexable fields.
/// Called from <see cref="FormRecordAppService"/> within the same UoW.
/// </summary>
public class FormRecordIndexService : ITransientDependency
{
    protected IFormRecordIndexRepository IndexRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }

    public FormRecordIndexService(
        IFormRecordIndexRepository indexRepository,
        IGuidGenerator guidGenerator)
    {
        IndexRepository = indexRepository;
        GuidGenerator = guidGenerator;
    }

    /// <summary>
    /// Rebuilds projection rows for all indexable fields in <paramref name="record"/>.
    /// Deletes existing rows first, then inserts fresh rows.
    /// </summary>
    public virtual async Task UpsertAsync(
        FormRecord record,
        FormDefinition definition,
        Dictionary<string, object?> values,
        CancellationToken cancellationToken = default)
    {
        await IndexRepository.DeleteByFormRecordIdAsync(record.Id, cancellationToken);

        var rows = new List<FormRecordIndex>();

        foreach (var field in definition.Fields.Where(f => f.IsIndexable))
        {
            if (!values.TryGetValue(field.Name, out var rawValue) || rawValue == null)
            {
                continue;
            }

            var row = new FormRecordIndex(
                GuidGenerator.Create(),
                record.TenantId,
                record.Id,
                record.FormKey,
                record.SchemaVersion,
                field.Name);

            PopulateRow(row, field, rawValue);
            rows.Add(row);
        }

        if (rows.Count > 0)
        {
            await IndexRepository.UpsertAsync(rows, cancellationToken);
        }
    }

    /// <summary>Removes all projection rows when a record is deleted.</summary>
    public virtual Task DeleteAsync(Guid formRecordId, CancellationToken cancellationToken = default) =>
        IndexRepository.DeleteByFormRecordIdAsync(formRecordId, cancellationToken);

    protected virtual void PopulateRow(FormRecordIndex row, FormField field, object rawValue)
    {
        switch (field.FieldType)
        {
            // String / text indexable
            case FormFieldType.Text:
            case FormFieldType.Select:
            case FormFieldType.Radio:
            case FormFieldType.Autocomplete:
            case FormFieldType.CascadingSelect:
            case FormFieldType.Status:
            case FormFieldType.Priority:
            case FormFieldType.Email:
            case FormFieldType.Phone:
            case FormFieldType.Url:
            case FormFieldType.IpAddress:
            case FormFieldType.NationalCode:
            case FormFieldType.Iban:
            case FormFieldType.PostalCode:
            case FormFieldType.Country:
            case FormFieldType.Culture:
            case FormFieldType.Barcode:
            case FormFieldType.QrCode:
            case FormFieldType.TimeZone:
            case FormFieldType.MonthYear:
            case FormFieldType.Week:
            case FormFieldType.Duration:
            case FormFieldType.Date:
            case FormFieldType.JalaliDate:
            case FormFieldType.Time:
                row.SetTextValue(rawValue?.ToString());
                break;

            // DateTime
            case FormFieldType.DateTime:
            case FormFieldType.JalaliDateTime:
                if (DateTime.TryParse(rawValue?.ToString(), out var dt))
                {
                    row.SetDateTimeValue(dt);
                }

                break;

            // Numeric
            case FormFieldType.Integer:
            case FormFieldType.Year:
            case FormFieldType.Decimal:
            case FormFieldType.Percentage:
            case FormFieldType.Slider:
            case FormFieldType.Rating:
            case FormFieldType.Progress:
            case FormFieldType.Likert:
                if (double.TryParse(rawValue?.ToString(), out var num))
                {
                    row.SetNumericValue(num);
                }

                break;

            case FormFieldType.Currency:
                // Index the amount
                if (rawValue is System.Collections.IDictionary currencyDict &&
                    currencyDict.Contains("amount") &&
                    double.TryParse(currencyDict["amount"]?.ToString(), out var amount))
                {
                    row.SetNumericValue(amount);
                }

                break;

            // Boolean
            case FormFieldType.Boolean:
            case FormFieldType.Checkbox:
            case FormFieldType.Switch:
            case FormFieldType.Consent:
                if (rawValue is bool b)
                {
                    row.SetNumericValue(b ? 1 : 0);
                }

                break;

            case FormFieldType.TriState:
                if (rawValue is bool tb)
                {
                    row.SetNumericValue(tb ? 1 : 0);
                }

                break;

            // Guid lookups
            case FormFieldType.UserLookup:
            case FormFieldType.OrganizationUnitLookup:
            case FormFieldType.RoleLookup:
                if (Guid.TryParse(rawValue?.ToString(), out var guid))
                {
                    row.SetGuidValue(guid);
                }

                break;

            case FormFieldType.EntityLookup:
            case FormFieldType.FormRecordLookup:
                // Index the id from { entityType, id } or { formKey, recordId }
                if (rawValue is System.Collections.IDictionary lookupDict)
                {
                    var idVal = lookupDict.Contains("id") ? lookupDict["id"] : lookupDict.Contains("recordId") ? lookupDict["recordId"] : null;
                    if (idVal != null && Guid.TryParse(idVal.ToString(), out var lookupGuid))
                    {
                        row.SetGuidValue(lookupGuid);
                    }
                }

                break;

            case FormFieldType.Tag:
            case FormFieldType.Tags:
                // For tag filters, TagLink join is used instead of the index — no projection needed.
                break;

            case FormFieldType.Hidden:
                // Best-effort scalar indexing for Hidden fields
                if (Guid.TryParse(rawValue?.ToString(), out var hGuid))
                {
                    row.SetGuidValue(hGuid);
                }
                else if (double.TryParse(rawValue?.ToString(), out var hNum))
                {
                    row.SetNumericValue(hNum);
                }
                else
                {
                    row.SetTextValue(rawValue?.ToString());
                }

                break;
        }
    }
}
