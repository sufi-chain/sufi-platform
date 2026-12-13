using Volo.Abp;

using Volo.Abp.Domain.Services;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class HooshvareDefinitionManager : DomainService

{

    public virtual HooshvareDefinition Create(

        string sourceModule,

        string displayName,

        HooshvareKind kind,

        string purpose,

        Guid workspaceId,

        string systemPrompt,

        bool persistChatSession,

        bool isPublic = false,

        string? localizationResourceName = null)

    {

        if (workspaceId == Guid.Empty)

        {

            throw new BusinessException(AIHooshvareErrorCodes.WorkspaceRequired);

        }



        var definition = new HooshvareDefinition(

            GuidGenerator.Create(),

            CurrentTenant.Id,

            sourceModule,

            displayName,

            kind,

            purpose,

            workspaceId,

            systemPrompt,

            persistChatSession,

            isPublic);



        definition.EnsureCustomKey();

        definition.SetLocalizationResourceName(localizationResourceName);



        return definition;

    }

}

