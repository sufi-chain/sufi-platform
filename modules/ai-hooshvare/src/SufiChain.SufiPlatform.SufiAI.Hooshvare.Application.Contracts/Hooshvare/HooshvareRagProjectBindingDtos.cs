using System.ComponentModel.DataAnnotations;

using SufiChain.SufiPlatform.Application.Dtos;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class HooshvareRagProjectBindingDto : FullAuditedEntityDto<Guid>

{

    public Guid? TenantId { get; set; }



    public Guid HooshvareId { get; set; }



    public Guid ProjectId { get; set; }



    public string SourceName { get; set; } = string.Empty;



    public bool IsEnabled { get; set; }

}



public class HooshvareRagProjectConsumerDto : EntityDto<Guid>

{

    public Guid HooshvareId { get; set; }



    public string HooshvareName { get; set; } = string.Empty;



    public string SourceName { get; set; } = string.Empty;



    /// <summary>Translated label for <see cref="SourceName"/> in the current UI culture.</summary>

    public string SourceDisplayName { get; set; } = string.Empty;



    public bool IsEnabled { get; set; }

}



public class CreateHooshvareRagProjectBindingDto

{

    [Required]

    public Guid ProjectId { get; set; }



    [Required]

    [StringLength(128)]

    public string SourceName { get; set; } = HooshvareRagSourceNames.HelpDeskKnowledgeBase;

}



public class SetHooshvareRagProjectBindingInput

{

    public bool Enabled { get; set; }

}



public class GetHooshvareRagProjectBindingsInput

{

    public Guid? ProjectId { get; set; }



    [StringLength(128)]

    public string? SourceName { get; set; }



    public bool IncludeDisabled { get; set; }

}

