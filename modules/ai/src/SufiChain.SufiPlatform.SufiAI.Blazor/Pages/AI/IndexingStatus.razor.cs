using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI.Blazor.Workspaces;
using SufiChain.SufiPlatform.SufiAI.RAG;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiBlazor.Components.Feedback;
using SufiChain.SufiBlazor.Components;

namespace SufiChain.SufiPlatform.SufiAI.Blazor.Pages.AI;

public partial class IndexingStatus : AIComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadWorkspaces = "load-workspaces";
        public const string LoadSources = "load-sources";
        public const string StartIndexing = "start-indexing";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    

    private SbDataGrid<DocumentSourceDto>? _gridRef;
    private int _pageIndex = 0;
    private int _pageSize = 20;
    private long _totalCount;

    private List<WorkspaceDto> _workspaces = new();
    private bool _workspacesResolved;
    private bool _workspacesFailed;
    private bool _availabilityResolved;
    private Guid? _selectedWorkspaceId;
    private List<DocumentSourceDto> _documentSources = new();
    private RagAvailabilityDto _availability = new();

    protected override void OnInitialized()
    {
        LoadingStates[LoadingKeys.LoadWorkspaces] = true;
    }

    protected override async Task OnInitializedAsync()
    {
        SetupPageLayout();
        await LoadAvailabilityAsync();
        await LoadWorkspacesAsync();
    }

    private void SetupPageLayout()
    {
        PageLayout.Title = L["IndexingStatus"];
    }

    private async Task LoadAvailabilityAsync()
    {
        _availability = await RAGAppService.GetAvailabilityAsync();
        _availabilityResolved = true;
    }

    private Task LoadWorkspacesAsync()
    {
        _workspacesFailed = false;
        if (_workspaces.Count == 0)
        {
            _workspacesResolved = false;
        }

        return ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                _workspaces = await WorkspacePagedListLoader.LoadAllActiveAsync(WorkspaceAppService);
                _workspacesFailed = false;
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception exception)
            {
                _workspacesFailed = true;
                Logger.LogWarning(exception, "Indexing workspaces could not be loaded.");
            }
            finally
            {
                _workspacesResolved = true;
            }
        }, LoadingKeys.LoadWorkspaces);
    }

    private async Task OnWorkspaceChangedAsync(Guid? workspaceId)
    {
        _selectedWorkspaceId = workspaceId;
        if (_selectedWorkspaceId.HasValue)
        {
            await ExecuteWithLoadingAsync(async () =>
            {
                if (_gridRef != null)
                {
                    await _gridRef.RefreshDataAsync();
                }
            });
        }
    }

    private async Task<SbDataResponse<DocumentSourceDto>> LoadDocumentSourcesDataAsync(SbDataRequest request)
    {
        if (!_selectedWorkspaceId.HasValue)
        {
            return new SbDataResponse<DocumentSourceDto>(new List<DocumentSourceDto>(), 0);
        }

        if (!_availability.IsAvailable)
        {
            return new SbDataResponse<DocumentSourceDto>(new List<DocumentSourceDto>(), 0);
        }

        var workspaceName = _workspaces.FirstOrDefault(item => item.Id == _selectedWorkspaceId.Value)?.Name;
        _documentSources = await RAGAppService.GetDocumentSourcesAsync(workspaceName);
        _totalCount = _documentSources.Count;
        
        var pagedSources = _documentSources
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        return new SbDataResponse<DocumentSourceDto>(pagedSources, _totalCount);
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
    }

    private async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
    }

    private async Task RefreshStatusAsync()
    {
        if (_selectedWorkspaceId.HasValue)
        {
            await ExecuteWithLoadingAsync(async () =>
            {
                if (_gridRef != null)
                {
                    await _gridRef.RefreshDataAsync();
                }
            });
        }
    }

    private async Task StartIndexingAsync(DocumentSourceDto source)
    {
        if (!_selectedWorkspaceId.HasValue)
        {
            return;
        }

        if (!_availability.IsAvailable)
        {
            return;
        }

        var workspace = _workspaces.FirstOrDefault(w => w.Id == _selectedWorkspaceId.Value);
        if (workspace == null)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await RAGAppService.StartIndexingAsync(workspace.Name, source.RequestName);
            await Message.SuccessAsync(L["IndexingStartedSuccessfully"]);
            if (_gridRef != null)
            {
                await _gridRef.RefreshDataAsync();
            }
        });
    }

    private SbColor GetStatusColor(IndexingStatusType status)
    {
        return status switch
        {
            IndexingStatusType.Pending => SbColor.Default,
            IndexingStatusType.Indexing => SbColor.Info,
            IndexingStatusType.Complete => SbColor.Success,
            IndexingStatusType.Failed => SbColor.Danger,
            _ => SbColor.Default
        };
    }

    private string GetStatusText(IndexingStatusType status)
    {
        return status switch
        {
            IndexingStatusType.Pending => L["Pending"],
            IndexingStatusType.Indexing => L["Indexing"],
            IndexingStatusType.Complete => L["Complete"],
            IndexingStatusType.Failed => L["Failed"],
            _ => L["Unknown"]
        };
    }

    private string GetAvailabilityMessage()
    {
        return string.IsNullOrWhiteSpace(_availability.Message)
            ? L["RagUnavailable"]
            : _availability.Message!;
    }
}
