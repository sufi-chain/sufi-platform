using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Anonymous submission payload. The caller cannot set the source module or link the record to a workflow.
/// </summary>
public class PublicFormSubmitInput
{
    [Required]
    public Dictionary<string, object?> Values { get; set; } = new();
}
