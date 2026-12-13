using SufiChain.SufiPlatform.SufiForms.Records.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;

public class EnqueueExportJobDto
{
    /// <summary>Query filters to apply during export. Null means export all records.</summary>
    public FormQueryInput? Filter { get; set; }
}
