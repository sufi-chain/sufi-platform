using Riok.Mapperly.Abstractions;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Volo.Abp.Mapperly;

namespace SufiChain.SufiPlatform.SufiCMS.Mapping;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class RedirectRuleToDtoMapper : MapperBase<RedirectRule, RedirectRuleDto>
{
    public override partial RedirectRuleDto Map(RedirectRule source);
    public override partial void Map(RedirectRule source, RedirectRuleDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class RobotsTxtToDtoMapper : MapperBase<RobotsTxt, RobotsTxtDto>
{
    public override partial RobotsTxtDto Map(RobotsTxt source);
    public override partial void Map(RobotsTxt source, RobotsTxtDto destination);
}
