namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

/// <summary>
/// How a HelpDesk project chooses which Identity organization units appear in intake.
/// </summary>
public enum TicketIntakeOuMode
{
    /// <summary>The root unit and every descendant whose code sits under that root.</summary>
    Subtree = 1,

    /// <summary>Only the units the project listed.</summary>
    Selection = 2
}
