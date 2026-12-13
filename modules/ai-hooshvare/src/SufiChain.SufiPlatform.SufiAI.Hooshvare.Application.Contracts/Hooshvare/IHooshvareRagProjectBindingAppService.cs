using Volo.Abp.Application.Services;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public interface IHooshvareRagProjectBindingAppService : IApplicationService

{

    Task<List<HooshvareRagProjectConsumerDto>> GetProjectConsumersAsync(

        Guid projectId,

        string sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase);



    Task<List<HooshvareRagProjectBindingDto>> GetListAsync(

        Guid hooshvareId,

        GetHooshvareRagProjectBindingsInput input);



    Task<HooshvareRagProjectBindingDto> AddAsync(

        Guid hooshvareId,

        CreateHooshvareRagProjectBindingDto input);



    Task<HooshvareRagProjectBindingDto> SetAsync(

        Guid hooshvareId,

        Guid projectId,

        SetHooshvareRagProjectBindingInput input,

        string sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase);



    Task RemoveAsync(

        Guid hooshvareId,

        Guid projectId,

        string sourceName = HooshvareRagSourceNames.HelpDeskKnowledgeBase);

}

