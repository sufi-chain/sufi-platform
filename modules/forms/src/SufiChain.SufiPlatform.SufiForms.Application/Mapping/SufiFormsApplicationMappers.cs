using Riok.Mapperly.Abstractions;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;
using Volo.Abp.Mapperly;

namespace SufiChain.SufiPlatform.SufiForms.Mapping;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class FormDefinitionToDtoMapper : MapperBase<FormDefinition, FormDefinitionDto>
{
    public override partial FormDefinitionDto Map(FormDefinition source);
    public override partial void Map(FormDefinition source, FormDefinitionDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class FormDefinitionToListItemDtoMapper : MapperBase<FormDefinition, FormDefinitionListItemDto>
{
    [MapperIgnoreTarget(nameof(FormDefinitionListItemDto.FieldCount))]
    public override partial FormDefinitionListItemDto Map(FormDefinition source);

    [MapperIgnoreTarget(nameof(FormDefinitionListItemDto.FieldCount))]
    public override partial void Map(FormDefinition source, FormDefinitionListItemDto destination);

    public override void AfterMap(FormDefinition source, FormDefinitionListItemDto destination)
    {
        destination.FieldCount = source.Fields?.Count ?? 0;
    }
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class FormFieldToDtoMapper : MapperBase<FormField, FormFieldDto>
{
    public override partial FormFieldDto Map(FormField source);
    public override partial void Map(FormField source, FormFieldDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class FormDataJobToDtoMapper : MapperBase<FormDataJob, FormDataJobDto>
{
    public override partial FormDataJobDto Map(FormDataJob source);
    public override partial void Map(FormDataJob source, FormDataJobDto destination);

    public override void AfterMap(FormDataJob source, FormDataJobDto destination)
    {
        destination.CreationTime = source.CreationTime;
    }
}
