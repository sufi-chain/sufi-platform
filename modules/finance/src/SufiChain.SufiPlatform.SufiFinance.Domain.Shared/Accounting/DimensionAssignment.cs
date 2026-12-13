namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Identifies a dimension value applied to an accounting line.
/// </summary>
public sealed record DimensionAssignment(Guid DimensionId, Guid ValueId);
