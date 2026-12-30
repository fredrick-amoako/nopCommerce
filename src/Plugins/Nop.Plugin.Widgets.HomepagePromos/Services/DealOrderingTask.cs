using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Widgets.HomepagePromos.Services;

/// <summary>
/// Puts deals first on a schedule, to catch dated discounts starting and ending, which no save announces
/// </summary>
public class DealOrderingTask : IScheduleTask
{
    private readonly DealOrderingService _dealOrderingService;

    public DealOrderingTask(DealOrderingService dealOrderingService)
    {
        _dealOrderingService = dealOrderingService;
    }

    public Task ExecuteAsync() => _dealOrderingService.ReorderAsync();
}
