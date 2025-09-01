using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models.TaskScheduler;
using Nucleus.Extensions;
using Microsoft.Extensions.Logging;

namespace Nucleus.Core.ScheduledTasks
{
	[System.ComponentModel.DisplayName("Nucleus Core: Truncate Scheduled Task History")]
	public class TruncateScheduledTaskHistoryScheduledTask : IScheduledTask
	{
		private IScheduledTaskManager ScheduledTaskManager { get; }
    private ILogger Logger { get; }

    public TruncateScheduledTaskHistoryScheduledTask(IScheduledTaskManager scheduledTaskManager, ILogger<TruncateScheduledTaskHistoryScheduledTask> logger)
		{
			this.ScheduledTaskManager = scheduledTaskManager;
      this.Logger = logger;
    }

    public ScheduledTask CreateDefault()
    {
      return new()
      {
        InstanceType = ScheduledTask.InstanceTypes.PerServer,
        Interval = 3,
        IntervalType = ScheduledTask.Intervals.Days,
        Enabled = true,
        Name = "Truncate Scheduled Task History",
        TypeName = this.GetType().ShortTypeName(),
        KeepHistoryCount = 10
      };
    }

    public Task InvokeAsync(RunningTask task, IProgress<ScheduledTaskProgress> progress, CancellationToken cancellationToken)
		{
			return TruncateScheduledTaskHistory(progress, cancellationToken);
		}

		private async Task TruncateScheduledTaskHistory(IProgress<ScheduledTaskProgress> progress, CancellationToken cancellationToken)
		{
			foreach (ScheduledTask task in await this.ScheduledTaskManager.List())
			{
        cancellationToken.ThrowIfCancellationRequested();
        int count = await this.ScheduledTaskManager.TruncateHistory(task);

        this.Logger?.LogInformation("Truncated {count} history records for task '{taskName}'.", count, task.Name);        
      }

			progress.Report(new ScheduledTaskProgress() { Status = ScheduledTaskProgress.State.Succeeded });
		}

	}
}
