namespace SufiChain.SufiPlatform.SufiForms.Enums;

/// <summary>
/// Lifecycle state of a <c>FormDefinition</c>.
/// </summary>
public enum FormPublishState
{
    /// <summary>Under construction; not accepting new records.</summary>
    Draft = 0,

    /// <summary>Live; new records use the current schema version.</summary>
    Published = 1,

    /// <summary>Retired; old records kept; no new records accepted.</summary>
    Archived = 2
}
