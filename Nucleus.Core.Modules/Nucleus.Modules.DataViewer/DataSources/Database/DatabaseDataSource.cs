using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataSources.Database;


[DisplayName("Database")]
public class DatabaseDataSource : IDataSource
{
  private IOptions<Nucleus.Abstractions.Models.Configuration.DatabaseOptions> DatabaseOptions { get; }

  private DatabaseDataSourceSettings Settings { get; set; }

  public DatabaseDataSource(IOptions<Nucleus.Abstractions.Models.Configuration.DatabaseOptions> databaseOptions, DatabaseDataSourceSettings settings)
  {
    this.Settings = settings;
    this.DatabaseOptions = databaseOptions;
  }

  public string SettingsPath => "/Extensions/DataViewer/DataSources/Database/Settings.cshtml";

  public Task<IDataSourceSettings> GetSettings(PageModule module)
  {
    DatabaseDataSourceSettings settings = this.Settings;
    settings.GetSettings(module);
    return Task.FromResult(settings as IDataSourceSettings);
  }

  public Task UseSettings(IDataSourceSettings settings)
  {
    this.Settings = settings as DatabaseDataSourceSettings;
    return Task.CompletedTask;
  }

  public Task SetSettings(PageModule module, IDataSourceSettings settings)
  {
    (settings as DatabaseDataSourceSettings)?.SetSettings(module);
    return Task.CompletedTask;
  }

  public async Task<Models.Results> Execute(Dictionary<string, object> parameters)
  {
    Models.Results results = new();
    string connectionString;
    Nucleus.Data.Common.IDatabaseProvider provider;

    if (this.Settings.CommandType == CommandType.Text)
    {
      if (!ValidateSql(this.Settings.CommandText, out string cleanedSql))
      {
        throw new InvalidOperationException("The SQL query contains potentially dangerous operations.");
      }
      else
      {
        this.Settings.CommandText = cleanedSql;
      }
    }

    if (this.Settings.Connection == DatabaseDataSourceSettings.CUSTOM_CONNECTION_KEY)
    {
      provider = CreateProviderFromDatabaseTypeKey(this.Settings.DatabaseTypeKey);

      if (provider == null)
      {
        // module is not configured
        return null;
      }
      connectionString = this.Settings.ConnectionString;
    }
    else
    {
      // use a connection from the database configuration
      Abstractions.Models.Configuration.DatabaseConnectionOption connection = this.DatabaseOptions.Value.Connections.Where(connection => $"Connection:{connection.Key}" == this.Settings.Connection)
        .FirstOrDefault();

      if (connection == null)
      {
        // module is not configured, or the connection has been removed
        return null;
      }

      provider = CreateProviderFromDatabaseTypeKey(connection.Type);
      connectionString = connection.ConnectionString;
    }

    using (System.Data.Common.DbConnection connection = provider.CreateConnection(connectionString))
    {
      connection.Open();
      using (System.Data.Common.DbCommand command = connection.CreateCommand())
      {
        command.CommandType = this.Settings.CommandType;
        command.CommandText = this.Settings.CommandText;

        foreach (var item in parameters)
        {
          System.Data.Common.DbParameter parameter = command.CreateParameter();
          parameter.ParameterName = item.Key;
          parameter.Value = item.Value ?? DBNull.Value;
          command.Parameters.Add(parameter);
        }

        using (System.Data.Common.DbDataReader reader = await command.ExecuteReaderAsync())
        {
          // get column names
          results.Columns = Enumerable.Range(0, reader.FieldCount)
            .Select(index => reader.GetName(index))
            .Select(key => new Models.Column() { Key = key })
            .ToList();

          // get values

          // .ToList at the end of this line is important: it forces the evaluation of the IEnumerable and prevents deferred
          //  execution, which would fail because the connection, command and reader are closed after the using block(s) end.
          //  rows.Add(new() { Values = Enumerable.Range(0, reader.FieldCount).Select(index => reader.GetValue(index)).ToList() }); 
          results.Rows = AsEnumerable(reader)
            .Select(values => new Models.Row() { Values = values.ToList() })
            .ToList();
        }
      }
    }

    return results;
  }

  private static IEnumerable<IEnumerable<object>> AsEnumerable(System.Data.Common.DbDataReader reader)
  {
    while (reader.Read())
    {
      yield return Enumerable.Range(0, reader.FieldCount).Select(index => reader.GetValue(index)).ToList();
    }
  }

  private static Nucleus.Data.Common.IDatabaseProvider CreateProviderFromDatabaseTypeKey(string key)
  {
    foreach (Type implementation in GetDatabaseProviders())
    {
      if (Activator.CreateInstance(implementation) is Nucleus.Data.Common.IDatabaseProvider instance)
      {
        if (instance.TypeKey() == key)
        {
          return instance;
        }
      }
    }

    return null;
  }


  private Boolean ValidateSql(string sql, out string cleanedSql)
  {
    if (string.IsNullOrWhiteSpace(sql))
    {
      cleanedSql = "";
      return false;
    }

    // Remove comments and trim whitespace
    cleanedSql = Regex.Replace(sql, @"/\*.*?\*/|--.*", "", RegexOptions.Singleline);
    cleanedSql = cleanedSql.Trim();

    // Check for SELECT at the beginning (case-insensitive)
    if (!cleanedSql.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }

    // Check for multiple statements (semicolons)
    if (cleanedSql.Contains(";") && cleanedSql.LastIndexOf(';') != cleanedSql.Length - 1)
    {
      // Allow a trailing semicolon, but not multiple within the statement
      return false;
    }

    List<string> DANGEROUS_SQL_KEYWORDS =
    [
      "INSERT",
      "UPDATE",
      "DELETE",
      "DROP",
      "ALTER",
      "TRUNCATE",
      "EXEC",
      "EXECUTE",
      "MERGE",
      "CALL",
      "CREATE",
      "REPLACE"
    ];
    
    // Basic check for dangerous keywords
    string[] words = cleanedSql
      .Split(new char[] { ' ', '\r', '\n', '\t', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
      .Select(word => word.Trim().ToUpperInvariant())
      .ToArray();

    if (words.Any(word => DANGEROUS_SQL_KEYWORDS.Contains(word)))
    {
      return false;
    }

    return true;
  }



  private static IEnumerable<Type> GetDatabaseProviders()
  {
    IEnumerable<Type> providers = System.Runtime.Loader.AssemblyLoadContext.All
      .SelectMany(context => context.Assemblies)
      .SelectMany(assm => GetTypes(assm)
        .Where(type => typeof(Nucleus.Data.Common.IDatabaseProvider).IsAssignableFrom(type) && !type.Equals(typeof(Nucleus.Data.Common.IDatabaseProvider))));

    return providers;
  }

  private static Type[] GetTypes(System.Reflection.Assembly assembly)
  {
    try
    {
      return assembly.GetExportedTypes();
    }
    catch (System.Reflection.ReflectionTypeLoadException)
    {
      return [];
    }
  }
}
