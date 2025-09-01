using System;
using Nucleus.Data.EntityFramework;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Nucleus.Modules.DataViewer.Models;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataProviders;

public class DataViewerDbContext : Nucleus.Data.EntityFramework.DbContext
{
  public DbSet<Models.Column> Columns { get; set; }
  public DbSet<Models.Parameter> Parameters { get; set; }

  public DataViewerDbContext(DbContextConfigurator<DataViewerDataProvider> dbConfigurator, IHttpContextAccessor httpContextAccessor, ILoggerFactory loggerFactory) : base(dbConfigurator, httpContextAccessor, loggerFactory) { }

  /// <summary>
  /// Configure entity framework with schema information that it cannot automatically detect.
  /// </summary>
  /// <param name="builder"></param>
  protected override void OnModelCreating(ModelBuilder builder)
  {
    base.OnModelCreating(builder);

    builder.Entity<Column>().ToTable("DataViewerColumns");
    builder.Entity<Column>().HasKey(column => new { column.ModuleId, column.Key });
    builder.Entity<Column>().Ignore(column => column.IsDeleted);

    builder.Entity<Parameter>().ToTable("DataViewerParameters");
    builder.Entity<Parameter>().HasKey(parameter => new { parameter.ModuleId, parameter.Key });
    builder.Entity<Parameter>().Ignore(parm => parm.IsDeleted);

  }
}
