using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Modules.Maps.Models;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.Maps.DataProviders
{
	public interface IMapsDataProvider : IDisposable
	{
		//public Task<MapMarker> Get(Guid Id);
		public Task<IEnumerable<MapMarker>> ListMarkers(PageModule pageModule);
		public Task SaveMarker(PageModule pageModule, MapMarker mapMarker);
		public Task DeleteMarker(MapMarker mapMarker);

	}
}
