using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataSources.Database;


[DisplayName("Database")]
public class DatabaseDataSource : IDataSource
{
  private IHttpContextAccessor HttpContextAccessor { get; }

  private IOptions<DatabaseDataSourceSettings> Options { get; }

  private ILoggerFactory LoggerFactory { get; }

  public DatabaseDataSource(IHttpContextAccessor httpContextAccessor, IOptions<DatabaseDataSourceSettings> options, ILoggerFactory loggerFactory)
  {
    this.HttpContextAccessor = httpContextAccessor;
    this.Options = options;
    this.LoggerFactory = loggerFactory;
  }

  public string SettingsPath => "/Extensions/DataViewer/DataSources/Database/Settings.cshtml";

  public IDataSourceSettings GetSettings(PageModule module)
  {
    this.Options.Value.GetSettings(module);
    return this.Options.Value;
  }

  public void SetSettings(PageModule module, IDataSourceSettings settings)
  {
    (settings as DatabaseDataSourceSettings)?.SetSettings(module);
  }

  public async Task<Models.Results> Execute(object content)
  {
    Models.Results results = new();

    Nucleus.Data.Common.IDatabaseProvider provider = CreateProvider();

    if (provider == null)
    {
      // module is not configured
      return null;
    }

    using (System.Data.Common.DbConnection connection = provider.CreateConnection(this.Options.Value.ConnectionString))
    {
      connection.Open();
      using (System.Data.Common.DbCommand command = connection.CreateCommand())
      {
        command.CommandType = this.Options.Value.CommandType;
        command.CommandText = this.Options.Value.CommandText;

        using (System.Data.Common.DbDataReader reader = await command.ExecuteReaderAsync())
        {
          // get column names
          results.Keys = Enumerable.Range(0, reader.FieldCount)
            .Select(index => reader.GetName(index))
            .ToList();

          // get values
          
          // .ToList at the end of this line is important: it forces the evaluation of the IEnumerable and prevents deferred
          //  execution, which would fail because the connection, command and reader are closed after the using block(s) end.
          //  rows.Add(new() { Values = Enumerable.Range(0, reader.FieldCount).Select(index => reader.GetValue(index)).ToList() }); 
          results.Rows = AsEnumerable(reader)
            .Select(values => new Models.Row() { Values = values })
            .ToList();
        }
      }
    }

    return results;
  }

  public static IEnumerable<IEnumerable<object>> AsEnumerable(IDataReader reader)
  {
    while (reader.Read())
    {
      yield return Enumerable.Range(0, reader.FieldCount).Select(index => reader.GetValue(index)).ToList();
    }
  }

  private Nucleus.Data.Common.IDatabaseProvider CreateProvider()
  {
    foreach (Type implementation in GetDatabaseProviders())
    {
      if (Activator.CreateInstance(implementation) is Nucleus.Data.Common.IDatabaseProvider instance)
      {
        if (instance.TypeKey() == this.Options.Value.DatabaseTypeKey)
        {
          return instance;
        }
      }
    }

    return null;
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
      return Array.Empty<Type>();
    }
  }
}
