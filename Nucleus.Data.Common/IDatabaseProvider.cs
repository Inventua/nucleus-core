using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Models.Configuration;

namespace Nucleus.Data.Common
{
	/// <summary>
	/// Data provider configuration interface.
	/// </summary>
	public interface IDatabaseProvider
	{
		/// <summary>
		/// Database provider type key.
		/// </summary>
		/// <remarks>
		/// This value is used to represent the database provider in the database configuration file 'Type' property.
		/// </remarks>
		/// <returns></returns>
		public string TypeKey();
		
		/// <summary>
		/// Add data provider objects to the service collection for the data provider specified by TDataProvider if configuration 
		/// contains an entry specifying that the data provider uses the database provider implementing this interface.  
		/// </summary>
		/// <typeparam name="TDataProvider"></typeparam>
		/// <param name="services"></param>
		/// <param name="options"></param>
		/// <param name="schemaName"></param>
		/// <returns></returns>
		public IServiceCollection AddDataProvider<TDataProvider>(IServiceCollection services, DatabaseConnectionOption options, string schemaName)
			where TDataProvider : Nucleus.Data.Common.DataProvider;

		/// <summary>
		/// Return database diagnostics information if configuration contains an entry specifying that the data provider uses 
		/// the database provider implementing this interface.
		/// </summary>
		/// <param name="options"></param>
		/// <param name="schemaName"></param>
		/// <returns></returns>
		public Dictionary<string, string> GetDatabaseInformation(DatabaseConnectionOption options, string schemaName);

    /// <summary>
    /// Get a database connection for the specified connection string.  
    /// </summary>
    /// <param name="connectionString"></param>
    /// <returns></returns>
    /// <remarks>
    /// This method is used for special cases, where the caller needs a database connection that is not managed by 
    /// Entity Framework, such as for low-level database operations or cases where the caller needs to use System.Data 
    /// methods without results being bound to entities (classes).
    /// </remarks>
    public System.Data.Common.DbConnection CreateConnection(string connectionString);

    /// <summary>
    /// Return a list of available databases.  This method is used by the setup wizard.
    /// </summary>
    /// <param name="connectionString"></param>
    /// <returns></returns>
    public IEnumerable<string> ListDatabases(string connectionString);

    /// <summary>
    /// Test database connection.
    /// </summary>
    /// <param name="connectionString"></param>
    public void TestConnection(string connectionString);
	}
}
