using System;
using Nucleus.Data.EntityFramework;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Nucleus.LoadBalancing.Models;

namespace Nucleus.LoadBalancing.DataProviders
{
	public class LoadBalancingDbContext : Nucleus.Data.EntityFramework.DbContext
  {
		public DbSet<Server> Servers { get; set; }

    /// <inheritDoc />
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } 

    public LoadBalancingDbContext(DbContextConfigurator<LoadBalancingDataProvider> dbConfigurator, IHttpContextAccessor httpContextAccessor, ILoggerFactory loggerFactory) : base(dbConfigurator, httpContextAccessor, loggerFactory)
		{

		}

		/// <summary>
		/// Configure entity framework with schema information that it cannot automatically detect.
		/// </summary>
		/// <param name="builder"></param>
		protected override void OnModelCreating(ModelBuilder builder)
		{
			base.OnModelCreating(builder);

      builder.Entity<Server>()
        .HasOne(server => server.ApiKey)
        .WithMany()
        .HasForeignKey("ApiKeyId");

    }
	}
}
