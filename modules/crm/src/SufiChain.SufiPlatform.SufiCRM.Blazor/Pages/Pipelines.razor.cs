using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCRM.Components;
using SufiChain.SufiPlatform.SufiCRM.Pipelines;
using CrmErrorCodes = SufiChain.SufiPlatform.SufiCRM.CrmErrorCodes;

namespace SufiChain.SufiPlatform.SufiCRM.Pages;

public class PipelineStageFormRow
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public partial class Pipelines : CrmDealComponentBase
{
    [Inject] protected IPipelineAppService PipelineAppService { get; set; } = default!;

    private List<PipelineDto> _pipelines = new();
    private List<PipelineStageFormRow> _stages = new();
    private string _name = string.Empty;
    private string? _nameError;
    private bool _isDefault;
    private bool _editorOpen;
    private Guid? _editingId;

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        await ExecuteWithLoadingAsync(LoadAsync);
    }

    protected virtual async Task LoadAsync()
    {
        var result = await PipelineAppService.GetListAsync(new GetPipelinesInput { MaxResultCount = 50, SkipCount = 0 });
        _pipelines = result.Items.ToList();
    }

    protected virtual Task OpenCreateAsync()
    {
        _editingId = null;
        _name = string.Empty;
        _nameError = null;
        _isDefault = _pipelines.Count == 0;
        _stages = new List<PipelineStageFormRow> { new() };
        _editorOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task OpenEditAsync(PipelineDto pipeline)
    {
        _editingId = pipeline.Id;
        _name = pipeline.Name;
        _nameError = null;
        _isDefault = pipeline.IsDefault;
        _stages = pipeline.Stages.Select(x => new PipelineStageFormRow { Id = x.Id, Name = x.Name }).ToList();
        if (_stages.Count == 0)
        {
            _stages.Add(new PipelineStageFormRow());
        }

        _editorOpen = true;
        return Task.CompletedTask;
    }

    protected virtual void AddStage()
    {
        _stages.Add(new PipelineStageFormRow());
    }

    protected virtual void MoveStage(int index, int direction)
    {
        var target = index + direction;
        if (target < 0 || target >= _stages.Count)
        {
            return;
        }

        (_stages[index], _stages[target]) = (_stages[target], _stages[index]);
    }

    protected virtual async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(_name))
        {
            _nameError = L[CrmErrorCodes.PipelineNameRequired];
            await Message.WarnAsync(_nameError);
            return;
        }

        _nameError = null;
        _name = _name.Trim();

        var input = new CreateUpdatePipelineDto
        {
            Name = _name,
            IsDefault = _isDefault,
            Stages = _stages.Where(x => !string.IsNullOrWhiteSpace(x.Name))
                .Select(x => new StageInput { Id = x.Id, Name = x.Name })
                .ToList()
        };
        await ExecuteWithLoadingAsync(async () =>
        {
            if (_editingId.HasValue)
            {
                await PipelineAppService.UpdateAsync(_editingId.Value, input);
            }
            else
            {
                await PipelineAppService.CreateAsync(input);
            }

            await CloseEditorAsync();
            await LoadAsync();
        });
    }

    protected virtual async Task DeleteAsync(PipelineDto pipeline)
    {
        if (!await Message.ConfirmAsync(L["ConfirmDeletePipeline"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await PipelineAppService.DeleteAsync(pipeline.Id);
            await LoadAsync();
        });
    }

    protected virtual Task OnEditorOpenChangedAsync(bool open)
    {
        _editorOpen = open;
        return Task.CompletedTask;
    }

    protected virtual Task CloseEditorAsync()
    {
        _editorOpen = false;
        return Task.CompletedTask;
    }
}
