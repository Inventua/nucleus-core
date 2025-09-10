using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Data.Common;

namespace Nucleus.Core.DataProviders
{
	/// Provides create, read, update and delete functionality for the <see cref="UserSession"/> class.
	internal interface ISessionDataProvider : IDisposable
	{
		abstract Task SaveUserSession(UserSession session);
		abstract Task<UserSession> GetUserSession(Site site, Guid sessionId);
		abstract Task DeleteUserSession(UserSession session);
		abstract Task<int> DeleteExpiredSessions();
		abstract Task<long> CountUsersOnline(Site site);
	}
}
