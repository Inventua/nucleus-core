using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.LoadBalancing.Models;
using Nucleus.Abstractions.Models;

namespace Nucleus.LoadBalancing.DataProviders
{
	public interface ILoadBalancingDataProvider : IDisposable
	{
		public Task<List<Server>> ListServers();
		public Task SaveServer(Server server);
		public Task DeleteServer(Server server);

	}
}
