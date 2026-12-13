namespace SufiChain.SufiPlatform.SufiForms.Features;

/// <summary>
/// Feature flag names for the SufiForms module.
/// </summary>
public static class SufiFormsFeatures
{
    public const string GroupName = "SufiForms";

    /// <summary>Master switch — enables the SufiForms module for this edition/tenant.</summary>
    public const string Enable = GroupName + ".Enable";

    /// <summary>Allows operators to export records to CSV files.</summary>
    public const string Export = GroupName + ".Export";

    /// <summary>Allows operators to import records from CSV files.</summary>
    public const string Import = GroupName + ".Import";

    /// <summary>
    /// Lets an agent fill a form in chat. Off until a tenant turns it on. It is not a paid plan.
    /// </summary>
    public const string AgentFill = GroupName + ".AgentFill";

    public const string MaxForms = GroupName + ".Usage.MaxForms";
    public const string MaxRecordsPerForm = GroupName + ".Usage.MaxRecordsPerForm";
    public const string MaxSubmissionsPerMonth = GroupName + ".Usage.MaxSubmissionsPerMonth";
}

