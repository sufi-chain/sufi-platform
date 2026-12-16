using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI.MCP.Audit;

namespace SufiChain.SufiPlatform.SufiAI.Blazor.Pages.AI;

public partial class McpToolCallAudit
{
    [Inject]
    private IMcpToolCallAuditAppService AuditAppService { get; set; } = default!;

    private List<McpToolCallAuditLogDto> _items = new();
    private bool _loading;
    private string? _error;
    private string? _toolName;
    private string? _decision;

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _error = null;
        try
        {
            var result = await AuditAppService.GetListAsync(new GetMcpToolCallAuditLogsInput
            {
                ToolName = string.IsNullOrWhiteSpace(_toolName) ? null : _toolName.Trim(),
                Decision = string.IsNullOrWhiteSpace(_decision) ? null : _decision.Trim(),
                MaxResultCount = 100
            });
            _items = result.Items.ToList();
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "MCP tool-call audit list failed");
            _error = UserExceptionInformer.GetLocalizedMessage(ex);
            _items = new List<McpToolCallAuditLogDto>();
        }
        finally
        {
            _loading = false;
        }
    }
}
