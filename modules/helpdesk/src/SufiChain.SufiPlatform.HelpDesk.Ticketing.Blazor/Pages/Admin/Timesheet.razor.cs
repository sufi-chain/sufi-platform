using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Admin;

public partial class Timesheet : TicketingComponentBase
{
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketWorkLogAppService WorkLogs => LazyGetRequiredService(ref _workLogs);
    private ITicketWorkLogAppService? _workLogs;
    private ITicketAppService Tickets => LazyGetRequiredService(ref _tickets);
    private ITicketAppService? _tickets;

    private List<TicketProjectFilterOptionDto> _projects = [];
    private TicketTimesheetDto _sheet = new();
    private List<HourSeries> _series = [];
    private Guid? _userId;
    private DateOnly? _fromOn;
    private DateOnly? _toOn;
    private string _projectId = string.Empty;
    private string? _loadError;

    protected override async Task OnInitializedAsync()
    {
        UseStandaloneChrome(
            PageLayout,
            L["Menu:TicketingTimesheet"],
            new BreadcrumbItem(L["Menu:Ticketing"], "/panel/helpdesk/work"),
            new BreadcrumbItem(L["Menu:TicketingTimesheet"]));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        _fromOn = today.AddDays(-13);
        _toOn = today;
        _projects = (await Tickets.GetProjectFilterOptionsAsync()).Projects;
        if (HelpDeskProjectId is Guid projectId)
        {
            _projectId = projectId.ToString();
        }

        try
        {
            await LoadAsync();
        }
        catch (Exception exception)
        {
            _loadError = exception.Message;
        }
    }

    private Task OnUserChanged(Guid? userId)
    {
        _userId = userId;
        return Task.CompletedTask;
    }

    private async Task LoadAsync()
    {
        if (_fromOn is not DateOnly fromDay || _toOn is not DateOnly toDay)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _sheet = await WorkLogs.GetTimesheetAsync(new GetTicketTimesheetInput
            {
                UserId = _userId,
                ProjectId = Guid.TryParse(_projectId, out var projectId) ? projectId : null,
                From = DateTime.SpecifyKind(fromDay.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc),
                To = DateTime.SpecifyKind(toDay.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc)
            });
            ApplyCharts();
        }, "timesheet");
    }

    private void ApplyCharts()
    {
        _series =
        [
            Series(L["Ticketing:HoursByDay"], _sheet.ByDay, bucket => bucket.Label),
            Series(L["Ticketing:HoursByTicket"], _sheet.ByTicket, bucket => bucket.Label),
            Series(L["Ticketing:HoursByProject"], _sheet.ByProject, ProjectLabel)
        ];
        if (_userId == null)
        {
            var people = Series(L["Ticketing:HoursByPerson"], _sheet.ByUser, bucket => bucket.Label);
            if (people.Labels.Count > 0)
            {
                _series.Add(people);
            }
        }

        _series = _series.Where(series => series.Labels.Count > 0).ToList();
    }

    private HourSeries Series(
        string title,
        IEnumerable<TicketTimesheetBucketDto> buckets,
        Func<TicketTimesheetBucketDto, string> label)
    {
        var items = buckets.ToList();
        return new HourSeries(title, items.Select(label).ToList(), HoursOf(items));
    }

    private sealed record HourSeries(string Title, List<string> Labels, List<double> Values);

    private string ProjectLabel(TicketTimesheetBucketDto bucket)
    {
        var project = _projects.FirstOrDefault(item => item.Id.ToString() == bucket.Key);
        return project?.Name ?? L["Ticketing:NoProject"];
    }

    private static List<double> HoursOf(IEnumerable<TicketTimesheetBucketDto> buckets) =>
        buckets.Select(bucket => Math.Round(bucket.Minutes / 60d, 2)).ToList();

    private string Hours(int minutes) => (minutes / 60d).ToString("0.##");

    private string AverageHours()
    {
        if (_fromOn is not DateOnly fromDay || _toOn is not DateOnly toDay)
        {
            return Hours(0);
        }

        var days = Math.Max(1, toDay.DayNumber - fromDay.DayNumber + 1);
        return (_sheet.TotalMinutes / 60d / days).ToString("0.##");
    }

    private void OpenTicket(Guid id) => NavigationManager.NavigateTo($"/panel/helpdesk/tickets/{id}");
}
