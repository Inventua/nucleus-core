using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models.TaskScheduler;
using Nucleus.Abstractions.Managers;
using Nucleus.Extensions;

namespace Nucleus.Core.ScheduledTasks
{
	[System.ComponentModel.DisplayName("Nucleus Core: Cache Cleanup")]
	public class CollectCacheScheduledTask : IScheduledTask
	{
		private ICacheManager CacheManager { get; }
   
    public CollectCacheScheduledTask(ICacheManager cacheManager)
		{
			this.CacheManager = cacheManager;
    }

    public ScheduledTask CreateDefault()
    {
      return new() 
      {
        InstanceType = ScheduledTask.InstanceTypes.PerServer,
        Interval = 10,
        IntervalType = ScheduledTask.Intervals.Minutes,
        Enabled = true,
        Name = "Collect Cache",
        TypeName = this.GetType().ShortTypeName(),
        KeepHistoryCount = 10         
      };
    }

		public Task InvokeAsync(RunningTask task, IProgress<ScheduledTaskProgress> progress, CancellationToken cancellationToken)
		{
			return Task.Run(() => CollectCache(progress), cancellationToken);
		}
		
		private void CollectCache(IProgress<ScheduledTaskProgress> progress)
		{
			this.CacheManager.Collect();
			progress.Report(new ScheduledTaskProgress() { Status = ScheduledTaskProgress.State.Succeeded });			
		}

	}
}
