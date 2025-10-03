using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.ChangeTracker.Models;

namespace Nucleus.Extensions.ChangeTracker.DataProviders;

public interface IChangeTrackerDataProvider : IDisposable
{
  public Task<TrackedChange> Get(Guid Id);
  public Task<TrackedChange> GetLatest(Site site, string entityID, string entityType);
  public Task<List<TrackedChange>> List(Site site);
  public Task<List<TrackedChange>> List(Site site, Page page);
  public Task<List<TrackedChange>> List(Site site, Page page, PageModule pageModule);
  public Task Save(TrackedChange trackedChange);
  public Task Delete(TrackedChange trackedChange);
}