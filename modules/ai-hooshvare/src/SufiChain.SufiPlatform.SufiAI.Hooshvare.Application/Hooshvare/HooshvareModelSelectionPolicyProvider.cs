using System;

using System.Collections.Generic;

using System.Threading;

using System.Threading.Tasks;

using SufiChain.SufiPlatform.SufiAI;

using Volo.Abp.DependencyInjection;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



[Dependency(ReplaceServices = true)]

[ExposeServices(typeof(IAIHooshvareModelSelectionPolicyProvider))]

public class HooshvareModelSelectionPolicyProvider :

    IAIHooshvareModelSelectionPolicyProvider,

    ITransientDependency

{

    private readonly IHooshvareDefinitionRepository _definitionRepository;



    public HooshvareModelSelectionPolicyProvider(IHooshvareDefinitionRepository definitionRepository)

    {

        _definitionRepository = definitionRepository;

    }



    public virtual async Task<AIHooshvareModelSelectionPolicy?> FindAsync(

        Guid hooshvareId,

        CancellationToken cancellationToken = default)

    {

        var definition = await _definitionRepository.FindByIdAsync(hooshvareId, cancellationToken);

        if (definition == null)

        {

            return null;

        }



        return new AIHooshvareModelSelectionPolicy

        {

            HooshvareId = definition.Id,

            WorkspaceId = definition.WorkspaceId,

            AllowUserModelSelection = definition.AllowUserModelSelection,

            AllowedModelConfigurationIds = definition.AllowedModelConfigurationIds

        };

    }

}

