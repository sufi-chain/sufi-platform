using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatComposerVoiceButton : ChatPublicComponentBase, IDisposable
{
    [Parameter]
    public bool IsDisabled { get; set; }

    [Parameter]
    public string? Title { get; set; }

    [Parameter]
    public int MaxSeconds { get; set; } = 120;

    [Parameter]
    public bool IsRecording { get; set; }

    [Parameter]
    public EventCallback OnRecordingStarted { get; set; }

    [Parameter]
    public EventCallback OnRecordingStopped { get; set; }

    [Parameter]
    public EventCallback OnRecordingCancelled { get; set; }

    private int _elapsedSeconds;
    private CancellationTokenSource? _timerCts;

    protected override void OnParametersSet()
    {
        if (IsRecording && _timerCts == null)
        {
            StartTimer();
        }
        else if (!IsRecording)
        {
            StopTimer();
        }
    }

    protected async Task StartAsync()
    {
        if (IsDisabled || IsRecording)
        {
            return;
        }

        await OnRecordingStarted.InvokeAsync();
    }

    protected async Task StopAsync()
    {
        if (!IsRecording)
        {
            return;
        }

        StopTimer();
        await OnRecordingStopped.InvokeAsync();
    }

    protected async Task CancelAsync()
    {
        StopTimer();
        await OnRecordingCancelled.InvokeAsync();
    }

    protected string FormatElapsed()
    {
        var minutes = _elapsedSeconds / 60;
        var seconds = _elapsedSeconds % 60;
        return $"{minutes}:{seconds:D2}";
    }

    private void StartTimer()
    {
        StopTimer();
        _elapsedSeconds = 0;
        _timerCts = new CancellationTokenSource();
        _ = TickAsync(_timerCts.Token);
    }

    private void StopTimer()
    {
        var timerCts = Interlocked.Exchange(ref _timerCts, null);
        DisposeCancellationSource(timerCts);
        _elapsedSeconds = 0;
    }

    private async Task TickAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                _elapsedSeconds++;
                if (_elapsedSeconds >= MaxSeconds)
                {
                    await InvokeAsync(StopAsync);
                    return;
                }

                await InvokeAsync(StateHasChanged);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    public void Dispose()
    {
        StopTimer();
    }
}
