using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Nucleus.Modules.DataViewer.DataSources;

namespace Nucleus.Modules.DataViewer.ViewModels;

/// <summary>
/// View model for the DataViewer Settings view.
/// </summary>
public class Settings : Models.Settings
{
  public List<AvailableDataSourceType> DataSourceTypes { get; set; }

  public string DataSourceSettingsType { get; set; }

  public IDataSourceSettings DataSourceSettings { get; set; }

  public List<string> Layouts { get; set; } 

  public string SettingsPath { get; set; }

  public ViewDataDictionary SettingsViewData { get; set; }

  public List<Models.Parameter> Parameters { get; set; } 

  public List<Models.Column> Columns { get; set; }

  public class AvailableDataSourceType
  {
    public string Name { get; set; }
    public string ClassTypeName { get; set; }
  }
}
