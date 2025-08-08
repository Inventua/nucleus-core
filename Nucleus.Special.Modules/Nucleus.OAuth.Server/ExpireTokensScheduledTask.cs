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

namespace Nucleus.OAuth.Server
{
	[System.ComponentModel.DisplayName("Nucleus OAuth Server: Clean up Expired Tokens")]
	public class ExpireTokensScheduledTask : IScheduledTask
	{
		private ClientAppTokenManager ClientAppTokenManager { get; }

		public ExpireTokensScheduledTask(ClientAppTokenManager clientAppTokenManager)
		{
			this.ClientAppTokenManager = clientAppTokenManager;
		}

    public ScheduledTask CreateDefault()
    {
      return new()
      {
        InstanceType = ScheduledTask.InstanceTypes.PerInstance,
        Interval = 1,
        IntervalType = ScheduledTask.Intervals.Hours,
        Enabled = true,
        Name = "Remove Expired OAuth tokens",
        TypeName = this.GetType().ShortTypeName(),
        KeepHistoryCount = 10
      };
    }

    public Task InvokeAsync(RunningTask task, IProgress<ScheduledTaskProgress> progress, CancellationToken cancellationToken)
		{
			return Task.Run(()=> ExpireTokens(progress));
		}
		
		private async Task ExpireTokens(IProgress<ScheduledTaskProgress> progress)
		{
			await this.ClientAppTokenManager.ExpireTokens();
			
			progress.Report(new ScheduledTaskProgress() { Status = ScheduledTaskProgress.State.Succeeded });
			
		}

	}
}
