using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.TaskScheduler;

namespace Nucleus.Web.Admin.ViewModels
{	
	public class ScheduledTaskIndex
	{
		public Nucleus.Abstractions.Models.Paging.PagedResult<ScheduledTask> ScheduledTasks { get; set; } = new() { PageSize = 20 };

    public string FormatInterval(int interval, ScheduledTask.Intervals intervalType)
    {
      if (interval == 1 && intervalType.ToString().EndsWith('s'))
      {
        return $"{interval} {intervalType.ToString()[..^1].ToLower()}";
      }
      else
      {
        return $"{interval} {intervalType.ToString().ToLower()}";
      }
    }
  }
}
