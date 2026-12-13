namespace SufiChain.SufiPlatform.SufiForms.Fill;

/// <summary>
/// Asks the agent tool gate whether <c>forms.submit_form</c> must wait for approval.
/// The model cannot pass approval itself.
/// </summary>
public interface IFormFillApprovalGate
{
    Task<bool> PauseSubmitAsync(bool approved, CancellationToken cancellationToken = default);
}
