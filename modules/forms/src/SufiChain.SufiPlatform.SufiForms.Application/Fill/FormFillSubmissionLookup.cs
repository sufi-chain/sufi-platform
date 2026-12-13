using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Fill;

public interface IFormFillSubmissionLookup
{
    Task<FormRecord?> FindByExternalReferenceAsync(
        string formKey,
        string externalReference,
        CancellationToken cancellationToken = default);
}

public class FormFillSubmissionLookup : IFormFillSubmissionLookup, ITransientDependency
{
    private readonly IFormRecordRepository _records;

    public FormFillSubmissionLookup(IFormRecordRepository records)
    {
        _records = records;
    }

    public virtual async Task<FormRecord?> FindByExternalReferenceAsync(
        string formKey,
        string externalReference,
        CancellationToken cancellationToken = default)
    {
        var records = await _records.GetByExternalReferenceAsync(formKey, externalReference, cancellationToken);
        return records.FirstOrDefault();
    }
}
