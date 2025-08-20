using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Data.Common;

namespace Nucleus.Data.SqlServer
{
  /// <summary>
  /// SQL Server database provider for Nucleus.
  /// </summary>
  public class SqlServerProvider : IDatabaseProvider
  {
    private const string DATABASE_PROVIDER_TYPE = "SqlServer";

    /// <summary>
    /// Database provider type key.
    /// </summary>
    /// <remarks>
    /// This value is used to represent the database provider in the database configuration file 'Type' property.
    /// </remarks>
    /// <returns></returns>
    public string TypeKey()
    {
      return DATABASE_PROVIDER_TYPE;
    }

    /// <summary>
    /// Add SqlServer data provider objects to the service collection for the data provider specified by TDataProvider if configuration 
    /// contains an entry specifying that the data provider uses SqlServer.  This overload allows callers to specify their schema name instead 
    /// if using the default.
    /// </summary>
    /// <typeparam name="TDataProvider"></typeparam>
    /// <param name="services"></param>
    /// <param name="options"></param>
    /// <param name="schemaName"></param>
    /// <returns></returns>
    public IServiceCollection AddDataProvider<TDataProvider>(IServiceCollection services, DatabaseConnectionOption options, string schemaName)
      where TDataProvider : Nucleus.Data.Common.DataProvider
    {
      return AddSqlServer<TDataProvider>(services);
    }

    /// <summary>
    /// Add SqlServer data provider objects to the service collection for the data provider specified by TDataProvider if configuration 
    /// contains an entry specifying that the data provider uses SqlServer.  This overload allows callers to specify their schema name instead 
    /// of using the default.
    /// </summary>
    /// <typeparam name="TDataProvider"></typeparam>
    /// <param name="services"></param>
    /// <returns></returns>
    static private IServiceCollection AddSqlServer<TDataProvider>(IServiceCollection services)
      where TDataProvider : Nucleus.Data.Common.DataProvider
    {
      services.AddTransient<Nucleus.Data.Common.DataProviderMigration<TDataProvider>, Nucleus.Data.SqlServer.SqlServerDataProviderMigration<TDataProvider>>();
      services.AddSingleton<Nucleus.Data.EntityFramework.DbContextConfigurator<TDataProvider>, Nucleus.Data.SqlServer.SqlServerDbContextConfigurator<TDataProvider>>();

      return services;
    }

    /// <inheritDoc />
    public System.Data.Common.DbConnection CreateConnection(string connectionString)
    {
      return new Microsoft.Data.SqlClient.SqlConnection(connectionString);
    }

    /// <summary>
    /// Test the database connection.
    /// </summary>
    /// <param name="connectionString"></param>
    public void TestConnection(string connectionString)
    {
      using (System.Data.Common.DbConnection connection = CreateConnection(connectionString))
      {
        connection.Open();

        using (System.Data.Common.DbCommand command = connection.CreateCommand())
        {
          command.CommandText = "SELECT 1";
          command.ExecuteNonQuery();
          connection.Close();
        }
      }
    }

    /// <summary>
    /// Return a list of databases.
    /// </summary>
    /// <param name="connectionString"></param>
    /// <returns></returns>
    public IEnumerable<string> ListDatabases(string connectionString)
    {
      List<string> results = [];

      using System.Data.Common.DbConnection connection = CreateConnection(connectionString);
      connection.Open();

      using System.Data.Common.DbCommand command = connection.CreateCommand();
      command.CommandText = "SELECT Name FROM sys.databases WHERE state_desc = 'ONLINE' AND name NOT IN('master', 'tempdb', 'model', 'msdb')";

      using System.Data.Common.DbDataReader reader = command.ExecuteReader();

      try
      {
        while (reader.Read())
        {
          object name = reader.GetValue(reader.GetOrdinal("Name"));
          if (name != null)
          {
            results.Add(name.ToString());
          }
        }
      }
      finally
      {
        reader.Close();
      }

      connection.Close();

      return results;
    }

    /// <summary>
    /// Return database diagnostics information if configuration contains an entry specifying that the data provider uses 
    /// the database provider implementing this interface.
    /// </summary>
    public Dictionary<string, string> GetDatabaseInformation(DatabaseConnectionOption options, string schemaName)
    {
      Dictionary<string, string> results = [];

      System.Data.Common.DbConnection connection = CreateConnection(options.ConnectionString);
      connection.Open();

      results.Add("Server", ExecuteScalar(connection, "SELECT SERVERPROPERTY('ServerName')"));
      results.Add("Database", connection.Database);
      results.Add("Version", $"{ExecuteScalar(connection, "SELECT SERVERPROPERTY('ProductVersion')")} [{ExecuteScalar(connection, "SELECT SERVERPROPERTY('ProductUpdateReference')")}]");
      results.Add("Edition", ExecuteScalar(connection, "SELECT SERVERPROPERTY('Edition')"));

      results.Add("Transport Protocol", ExecuteScalar(connection, "SELECT CONNECTIONPROPERTY('net_transport')"));

      results.Add("Size", ExecuteReader(connection, "sp_spaceused", "database_size").ToString());

      if (Convert.ToInt32(ExecuteScalar(connection, "SELECT COUNT(*) FROM sys.tables WHERE name='Schema';")) > 0)
      {
        string schemaVersion = ExecuteScalar(connection, $"SELECT [SchemaVersion] FROM [Schema] WHERE [SchemaName]=@schemaName;", [new SqlParameter("@schemaName", schemaName)]);
        if (String.IsNullOrEmpty(schemaVersion) && schemaName == "*")
        {
          schemaVersion = ExecuteScalar(connection, $"SELECT [SchemaVersion] FROM [Schema] WHERE [SchemaName]=@schemaName;", [new SqlParameter("@schemaName", "Nucleus.Core")]);
        }
        results.Add("Schema Version", schemaVersion);
      }

      results.Add("Software", ExecuteScalar(connection, "SELECT @@VERSION"));

      connection.Close();

      return results;
    }

    private static string ExecuteScalar(System.Data.Common.DbConnection connection, string sql)
    {
      string result;

      using System.Data.Common.DbCommand command = connection.CreateCommand();

      command.CommandText = sql;
      result = Convert.ToString(command.ExecuteScalar());

      return result;
    }

    private static object ExecuteReader(System.Data.Common.DbConnection connection, string sql, string columnName)
    {
      using System.Data.Common.DbCommand command = connection.CreateCommand();

      command.CommandText = sql;

      using System.Data.Common.DbDataReader reader = command.ExecuteReader();

      try
      {
        if (reader.Read())
        {
          return reader.GetValue(reader.GetOrdinal(columnName));
        }
        else
        {
          return "";
        }
      }
      finally
      {
        reader.Close();
      }
    }

    private static string ExecuteScalar(System.Data.Common.DbConnection connection, string sql, System.Data.Common.DbParameter[] parameters)
    {
      object result;

      using System.Data.Common.DbCommand command = connection.CreateCommand();

      command.CommandText = sql;
      command.Parameters.AddRange(parameters);

      result = command.ExecuteScalar();

      return result == null ? "" : result.ToString();
    }
  }
}
