using System;
using Nucleus.Data.EntityFramework;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Nucleus.Modules.Maps.Models;

namespace Nucleus.Modules.Maps.DataProviders
{
	public class MapsDbContext : Nucleus.Data.EntityFramework.DbContext
	{
		public DbSet<MapMarker> MapMarkers { get; set; }

		public MapsDbContext(DbContextConfigurator<MapsDataProvider> dbConfigurator, IHttpContextAccessor httpContextAccessor, ILoggerFactory loggerFactory) : base(dbConfigurator, httpContextAccessor, loggerFactory)
		{

		}

		/// <summary>
		/// Configure entity framework with schema information that it cannot automatically detect.
		/// </summary>
		/// <param name="builder"></param>
		protected override void OnModelCreating(ModelBuilder builder)
		{
			base.OnModelCreating(builder);

			builder.Entity<MapMarker>().Property<Guid>("ModuleId");

			//builder.Entity<MapMarker>()
			//	.HasOne(mapMarker => mapMarker.la)
			//	.WithMany()
			//	.HasForeignKey("CategoryId");

			//builder.Entity<MapMarker>()
			//	.HasOne(document => document.File)
			//	.WithMany()
			//	.HasForeignKey("FileId");

		}
	}
}
