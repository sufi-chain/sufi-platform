namespace SufiChain.SufiPlatform.SufiCMS;

public enum PageKind
{
    Page = 0,
    Post = 1,
    Template = 2,
    Partial = 3
}

public enum PageStatus
{
    Draft = 0,
    Scheduled = 1,
    Published = 2,
    Unpublished = 3
}

public enum PageReviewStatus
{
    None = 0,
    InReview = 1,
    ChangesRequested = 2,
    Approved = 3
}

public enum PageRevisionSource
{
    Manual = 0,
    Inline = 1,
    Hooshvare = 2,
    Publish = 3,
    Import = 4
}

public enum CmsPendingActionKind
{
    Upload = 0,
    GenerateImage = 1,
    PromoteAttachment = 2,
    StyleChange = 3,
    SiteDraft = 4,
    ImportSite = 5,
    Redirect = 6,
    SectionPatch = 7,
    PublishPage = 8
}

public enum CmsPendingActionStatus
{
    Pending = 0,
    Confirmed = 1,
    Rejected = 2,
    Expired = 3,
    Failed = 4
}

public enum CmsMediaUsageKind
{
    Body = 0,
    Cover = 1,
    OgImage = 2
}

public enum CmsSectionActionType
{
    MoveUp = 0,
    MoveDown = 1,
    Duplicate = 2,
    Delete = 3,
    InsertFromTemplate = 4
}
