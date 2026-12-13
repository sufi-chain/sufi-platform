using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Tag facade for form records.  Delegates to <c>ITagLinkAppService</c> / <c>ITagAppService</c>
/// with EntityType = <c>SufiForms.FormRecord</c> and the form's configured scope.
/// </summary>
public interface IFormRecordTagAppService : IApplicationService
{
    /// <summary>Returns tags assigned to the given record, optionally filtered by scope.</summary>
    Task<List<TagDto>> GetTagsAsync(Guid formRecordId);

    /// <summary>Searches available tags in the form's scope.</summary>
    Task<List<TagDto>> SearchAsync(SearchFormRecordTagsInput input);

    /// <summary>Creates a new tag in the form's scope if it does not already exist.</summary>
    Task<TagDto> CreateTagAsync(CreateFormRecordTagDto input);

    /// <summary>Syncs the tag set for a record — adds missing, removes extras.</summary>
    Task SyncTagsAsync(Guid formRecordId, SyncFormRecordTagsInput input);
}

public class SearchFormRecordTagsInput
{
    public string? Scope { get; set; }
    public string? Filter { get; set; }
    public int MaxResultCount { get; set; } = 20;
}

public class CreateFormRecordTagDto
{
    public string Name { get; set; } = null!;
    public string Scope { get; set; } = SufiFormsConsts.DefaultTagScope;
}

public class SyncFormRecordTagsInput
{
    public string Scope { get; set; } = SufiFormsConsts.DefaultTagScope;
    public List<Guid> TagIds { get; set; } = new();
}
