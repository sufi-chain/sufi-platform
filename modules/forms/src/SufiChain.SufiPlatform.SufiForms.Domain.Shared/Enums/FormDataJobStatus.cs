namespace SufiChain.SufiPlatform.SufiForms.Enums;

/// <summary>
/// Lifecycle status of a <see cref="FormDataJobType"/> job.
/// </summary>
public enum FormDataJobStatus
{
    Pending = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
    Cancelled = 4
}
