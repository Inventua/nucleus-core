using System;
using System.Threading;
using System.Threading.Tasks;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models.TaskScheduler;
using Nucleus.Abstractions.Managers;
using Nucleus.Extensions;
using Microsoft.Extensions.Logging;

namespace Nucleus.Core.ScheduledTasks
{
	[System.ComponentModel.DisplayName("Nucleus Core: User Session Cleanup")]
	public class CollectSessionsScheduledTask : IScheduledTask
	{
		private ISessionManager SessionManager { get; }
    private ILogger Logger { get; }

    public CollectSessionsScheduledTask(ISessionManager sessionManager, ILogger<CollectSessionsScheduledTask> logger)
		{
			this.SessionManager = sessionManager;
      this.Logger = logger;
    }

    public ScheduledTask CreateDefault()
    {
      return new()
      {
        InstanceType = ScheduledTask.InstanceTypes.PerServer,
        Interval = 10,
        IntervalType = ScheduledTask.Intervals.Minutes,
        Enabled = true,
        Name = "Remove Expired Sessions",
        TypeName = this.GetType().ShortTypeName(),
        KeepHistoryCount = 10
      };
    }

    public Task InvokeAsync(RunningTask task, IProgress<ScheduledTaskProgress> progress, CancellationToken cancellationToken)
		{
			//return Task.Run(async () => await CollectExpiredSessions(progress));			
			return CollectExpiredSessions(progress);
		}
		
		private async Task CollectExpiredSessions(IProgress<ScheduledTaskProgress> progress)
		{
			int count = await this.SessionManager.DeleteExpiredSessions();
      this.Logger?.LogInformation("Removed {count} expired sessions.", count);

      progress.Report(new ScheduledTaskProgress() { Status = ScheduledTaskProgress.State.Succeeded });
		}
	}
}
