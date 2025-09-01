using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models.Cache;

namespace Nucleus.Modules.DataViewer;

public static	class CacheExtensions
{
	public static CacheCollection<string, Models.Results> DataViewerResultsCache (this ICacheManager cacheManager)
	{
		return cacheManager.Get<string , Models.Results>();
	}
}
