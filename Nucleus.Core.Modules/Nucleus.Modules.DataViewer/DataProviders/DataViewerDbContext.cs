using System;
using Nucleus.Data.EntityFramework;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Nucleus.Modules.DataViewer.Models;

namespace Nucleus.Modules.DataViewer.DataProviders;

/// <summary>
/// Entity Framework DbContext for DataViewer module, used to configure entity framework with schema information. .
/// </summary>
public class DataViewerDbContext : Nucleus.Data.EntityFramework.DbContext
{
  public DbSet<Models.Column> Columns { get; set; }
  public DbSet<Models.Parameter> Parameters { get; set; }
  public DbSet<Models.Header> Headers { get; set; }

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

    builder.Entity<Header>().ToTable("DataViewerHeaders");
    builder.Entity<Header>().HasKey(header => new { header.ModuleId, header.Name });
    builder.Entity<Header>().Ignore(header => header.IsDeleted);
  }
}
