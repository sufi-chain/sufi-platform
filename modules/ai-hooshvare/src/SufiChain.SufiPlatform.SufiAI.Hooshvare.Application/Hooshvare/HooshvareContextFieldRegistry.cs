using Volo.Abp.DependencyInjection;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class HooshvareContextFieldRegistry : IHooshvareContextFieldRegistry, ISingletonDependency

{

    public virtual bool IsRegistered(string? hooshvareKey) =>

        PlatformHooshvareContextFields.IsRegistered(hooshvareKey);



    public virtual IReadOnlyList<HooshvareContextFieldDescriptor> GetFields(string? hooshvareKey) =>

        PlatformHooshvareContextFields.GetFields(hooshvareKey);

}

