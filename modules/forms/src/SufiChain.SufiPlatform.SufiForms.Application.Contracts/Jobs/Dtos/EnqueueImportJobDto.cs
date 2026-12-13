using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;

public class EnqueueImportJobDto
{
    /// <summary>FileManager FileItemId of the uploaded CSV source file.</summary>
    [Required]
    public Guid SourceFileItemId { get; set; }
}
