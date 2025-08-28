using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.DataViewer.DataSources.Database;

public class DatabaseDataSourceSettings : IDataSourceSettings
{
  private static class SettingKeys
  {
    public const string DATABASE_TYPE = "database:type";
    public const string DATABASE_CONNECTION = "database:connection";
    public const string DATABASE_CUSTOM_CONNECTIONSTRING = "database:connectionstring";

    public const string DATABASE_COMMANDTYPE = "database:commandtype";
    public const string DATABASE_COMMANDTEXT  = "database:commandtext";
  }

  public const string CUSTOM_CONNECTION_KEY = "Custom";

  //public DatabaseDataSourceSettings(IOptions<Nucleus.Abstractions.Models.Configuration.DatabaseOptions> databaseOptions )
  //{
  //  this.AvailableDatabaseConnections = databaseOptions.Value.Connections
  //    .Select(connection => new KeyValuePair<string, string>($"Connection:{connection.Key}", connection.Key))
  //    .Append(new KeyValuePair<string, string>(CUSTOM_CONNECTION_KEY, CUSTOM_CONNECTION_KEY));
  //}

  public readonly string[] DatabaseTypeKeys = 
  [  
    "SqlServer",
    "Sqlite",
    "PostgreSql",
    "MySql"
  ];

  public string DatabaseTypeKey { get; set; }

  //public IEnumerable<KeyValuePair<string, string>> AvailableDatabaseConnections { get; set; }

  public IEnumerable<KeyValuePair<string, string>> GetAvailableDatabaseConnections(HttpContext context)
  {
    IOptions<Nucleus.Abstractions.Models.Configuration.DatabaseOptions> databaseOptions = context.RequestServices.GetService<IOptions<Nucleus.Abstractions.Models.Configuration.DatabaseOptions>>();

    return databaseOptions.Value.Connections
      .Select(connection => new KeyValuePair<string, string>($"Connection:{connection.Key}", connection.Key))
      .Prepend(new KeyValuePair<string, string>(CUSTOM_CONNECTION_KEY, $"[{CUSTOM_CONNECTION_KEY}]"));
  }

  public string Connection { get; set; }

  public string ConnectionString { get; set; }

  // System.Data.CommandType includes "TableDirect", which is not supported by any of the .net core database implementations, so 
  // we need to limit the choices by using our own enum
  public enum CommandTypes
  {
    Text = System.Data.CommandType.Text,

    [Display(Name = "Stored Procedure")]
    StoredProcedure = System.Data.CommandType.StoredProcedure
  }

  public System.Data.CommandType CommandType { get; set; } = System.Data.CommandType.Text;

  public string CommandText { get; set; }

  public void GetSettings(PageModule module)
  {
    this.DatabaseTypeKey = module.ModuleSettings.Get(SettingKeys.DATABASE_TYPE, this.DatabaseTypeKey);
    this.Connection = module.ModuleSettings.Get(SettingKeys.DATABASE_CONNECTION, this.Connection);
    this.ConnectionString = module.ModuleSettings.Get(SettingKeys.DATABASE_CUSTOM_CONNECTIONSTRING, this.ConnectionString);
    this.CommandType = module.ModuleSettings.Get(SettingKeys.DATABASE_COMMANDTYPE, this.CommandType);
    this.CommandText = module.ModuleSettings.Get(SettingKeys.DATABASE_COMMANDTEXT, this.CommandText);
  }


  public void SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(SettingKeys.DATABASE_TYPE, this.DatabaseTypeKey);
    module.ModuleSettings.Set(SettingKeys.DATABASE_CONNECTION, this.Connection);
    module.ModuleSettings.Set(SettingKeys.DATABASE_CUSTOM_CONNECTIONSTRING, this.ConnectionString);
    module.ModuleSettings.Set(SettingKeys.DATABASE_COMMANDTYPE, this.CommandType);
    module.ModuleSettings.Set(SettingKeys.DATABASE_COMMANDTEXT, this.CommandText);
  }
}
