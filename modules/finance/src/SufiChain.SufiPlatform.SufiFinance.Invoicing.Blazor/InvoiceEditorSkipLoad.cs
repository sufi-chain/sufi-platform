namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;

/// <summary>
/// Remembers a draft that was just created so the editor route change does not load it again.
/// A new component instance on the same circuit still sees this.
/// </summary>
public class InvoiceEditorSkipLoad
{
    public Guid? Id { get; set; }
}
