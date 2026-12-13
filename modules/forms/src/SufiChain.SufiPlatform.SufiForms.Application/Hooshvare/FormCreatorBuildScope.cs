using System.Threading;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;

/// <summary>
/// Server-owned authorization for one definition tool invocation. No prompt, tool argument,
/// playground context or ordinary hooshvare request can grant this capability.
/// </summary>
internal sealed class FormCreatorBuildScope : IDisposable
{
    private static readonly AsyncLocal<FormCreatorBuildScope?> Ambient = new();
    private readonly FormCreatorBuildScope? _previous;
    private int _claimed;
    public Guid? DefinitionId { get; }
    public CreateUpdateFormDefinitionDto? Definition { get; private set; }

    public FormCreatorBuildScope(Guid? definitionId)
    {
        DefinitionId = definitionId;
        _previous = Ambient.Value;
        Ambient.Value = this;
    }

    public static void Stage(Guid? definitionId, CreateUpdateFormDefinitionDto input)
    {
        var scope = Ambient.Value;
        if (scope == null || scope.DefinitionId != definitionId ||
            Interlocked.CompareExchange(ref scope._claimed, 1, 0) != 0)
            throw new BusinessException("SufiForms:CreatorConfirmationRequired");
        scope.Definition = input;
    }

    public void Dispose() => Ambient.Value = _previous;
}
