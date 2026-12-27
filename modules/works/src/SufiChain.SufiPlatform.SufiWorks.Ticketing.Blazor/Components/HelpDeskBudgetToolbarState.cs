namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;

public sealed class HelpDeskBudgetToolbarState
{
    public Func<Task>? Export { get; private set; }

    public string? ExportHref { get; private set; }

    public string? ExportName { get; private set; }

    public Func<Task>? AddBudget { get; private set; }

    public Func<Task>? AddManual { get; private set; }

    public Func<Task>? AddRoleRate { get; private set; }

    public Func<Task>? AddPersonRate { get; private set; }

    public Func<Task>? SaveBlock { get; private set; }

    public event Action? Changed;

    public void Publish(
        Func<Task>? export,
        string? exportHref,
        string? exportName,
        Func<Task>? addBudget,
        Func<Task>? addManual,
        Func<Task>? addRoleRate,
        Func<Task>? addPersonRate,
        Func<Task>? saveBlock)
    {
        Export = export;
        ExportHref = exportHref;
        ExportName = exportName;
        AddBudget = addBudget;
        AddManual = addManual;
        AddRoleRate = addRoleRate;
        AddPersonRate = addPersonRate;
        SaveBlock = saveBlock;
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (Export == null &&
            ExportHref == null &&
            AddBudget == null &&
            AddManual == null &&
            AddRoleRate == null &&
            AddPersonRate == null &&
            SaveBlock == null)
        {
            return;
        }

        Export = null;
        ExportHref = null;
        ExportName = null;
        AddBudget = null;
        AddManual = null;
        AddRoleRate = null;
        AddPersonRate = null;
        SaveBlock = null;
        Changed?.Invoke();
    }
}
