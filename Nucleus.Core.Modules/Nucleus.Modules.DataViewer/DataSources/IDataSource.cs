using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataSources;

/// <summary>
/// Defines a data source for the Data Viewer module.
/// </summary>
public interface IDataSource
{
  /// <summary>
  /// Relative path to the settings view for the data source. The path should include /Extensions/DataViewer/DataSources/...
  /// </summary>
  public string SettingsPath { get; }

  /// <summary>
  /// Read settings for the data source .
  /// </summary>
  /// <param name="module"></param>
  /// <returns></returns>
  public Task<IDataSourceSettings> GetSettings(PageModule module);

  /// <summary>
  /// Apply settings to the data source instance for temporary use when updating columns or testing settings.
  /// </summary>
  /// <param name="settings"></param>
  /// <returns></returns>
  public Task UseSettings(IDataSourceSettings settings);

  /// <summary>
  /// Save settings for the data source.
  /// </summary>
  /// <param name="module"></param>
  /// <param name="settings"></param>
  /// <returns></returns>
  public Task SetSettings(PageModule module, IDataSourceSettings settings);

  /// <summary>
  /// Execute the data source using the specified parameters and return the results.
  /// </summary>
  /// <param name="parameters"></param>
  /// <returns></returns>
  public Task<Models.Results> Execute(Dictionary<string, object> parameters);
}
