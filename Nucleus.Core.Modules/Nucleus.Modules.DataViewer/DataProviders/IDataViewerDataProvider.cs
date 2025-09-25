using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataProviders;

/// <summary>
/// Interface for the Data provider, used to manage configuration data (columns, parameters, headers).
/// </summary>
public interface IDataViewerDataProvider : IDisposable
{
  /// <summary>
  /// Get a list of columns for the specified module.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <returns></returns>
  public Task<List<Models.Column>> ListColumns(PageModule pageModule);

  /// <summary>
  /// Save (add or update) the specified column.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="column"></param>
  /// <returns></returns>
  public Task SaveColumn(PageModule pageModule, Models.Column column);

  /// <summary>
  /// Delete the specified column.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="column"></param>
  /// <returns></returns>
  public Task DeleteColumn(PageModule pageModule, Models.Column column);

  /// <summary>
  /// Get a list of parameters for the specified module.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <returns></returns>
  public Task<List<Models.Parameter>> ListParameters(PageModule pageModule);

  /// <summary>
  /// Save (add or update) the specified parameter.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="parameter"></param>
  /// <returns></returns>
  public Task SaveParameter(PageModule pageModule, Models.Parameter parameter);

  /// <summary>
  /// Delete the specified parameter.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="parameter"></param>
  /// <returns></returns>
  public Task DeleteParameter(PageModule pageModule, Models.Parameter parameter);

  /// <summary>
  /// Get a list of Http headers for the specified module.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <returns></returns>
  public Task<List<Models.Header>> ListHeaders(PageModule pageModule);

  /// <summary>
  /// Save (add or update) the specified Http header.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="header"></param>
  /// <returns></returns>
  public Task SaveHeader(PageModule pageModule, Models.Header header);

  /// <summary>
  /// Delete the specified Http header.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="header"></param>
  /// <returns></returns>
  public Task DeleteHeader(PageModule pageModule, Models.Header header);
}
