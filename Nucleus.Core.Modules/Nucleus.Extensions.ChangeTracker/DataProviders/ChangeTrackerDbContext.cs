using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nucleus.Data.Common;
using Nucleus.Data.EntityFramework;
using Nucleus.Extensions.ChangeTracker.Models;

namespace Nucleus.Extensions.ChangeTracker.DataProviders;
public class ChangeTrackerDbContext : Nucleus.Data.EntityFramework.DbContext
{
  public DbSet<TrackedChange> TrackedChanges { get; set; }

  public ChangeTrackerDbContext(DbContextConfigurator<ChangeTrackerDataProvider> dbConfigurator, IHttpContextAccessor httpContextAccessor, ILoggerFactory loggerFactory) : base(dbConfigurator, httpContextAccessor, loggerFactory)
  {

  }

  protected override void OnConfiguring(DbContextOptionsBuilder options)
  {
    base.OnConfiguring(options);
  }

  /// <summary>
  /// Configure entity framework with schema information that it cannot automatically detect.
  /// </summary>
  /// <param name="builder"></param>
  protected override void OnModelCreating(ModelBuilder builder)
  {
    base.OnModelCreating(builder);

    builder.Entity<TrackedChange>()
      .HasOne(change => change.ChangedBy)
      .WithMany();
  }
}
