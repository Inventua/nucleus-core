using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.DataSources;

namespace Nucleus.Modules.DataViewer.Controllers;

/// <summary>
/// Controller for the DataViewer module settings.
/// </summary>
[Extension("DataViewer")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
public class DataViewerSettingsController : Controller
{  
  private Context Context { get; }

  private IWebHostEnvironment WebHostEnvironment { get; }

  private IPageModuleManager PageModuleManager { get; }

  private IEnumerable<IDataSource> DataSources { get; }

  private Nucleus.Abstractions.Conversion.ITokenReplacementHandler TokenReplacementHandler { get; }

  private DataViewerManager DataViewerManager { get; }

  private ILogger Logger { get; }

  public DataViewerSettingsController(IWebHostEnvironment webHostEnvironment, Context Context, IPageModuleManager pageModuleManager, Nucleus.Abstractions.Conversion.ITokenReplacementHandler tokenReplacementHandler, IEnumerable<IDataSource> dataSources, DataViewerManager dataViewerManager, ILogger<DataViewerSettingsController> logger)
  {
    this.WebHostEnvironment = webHostEnvironment;
    this.Context = Context;
    this.PageModuleManager = pageModuleManager;
    this.DataViewerManager = dataViewerManager;
    this.TokenReplacementHandler = tokenReplacementHandler;
    this.DataSources = dataSources;
    this.Logger = logger;
  }

  /// <summary>
  /// Display the module settings page.
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Settings()
  {
    return View("Settings", await BuildSettingsViewModel(null));
  }

  /// <summary>
  /// Refresh the settings page.  This is used when the user clicks the "Test" button to validate connection settings.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> Settings(ViewModels.Settings viewModel)
  {
    return View("Settings", await BuildSettingsViewModel(viewModel));
  }

  /// <summary>
  /// Update the settings page when the user selects a different data source type.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> SelectDataSourceType(ViewModels.Settings viewModel)
  {
    return View("Settings", await BuildSettingsViewModel(viewModel));
  }

  /// <summary>
  /// Refresh the columns list.  This is used when the user clicks the "Refresh Columns" button to 
  /// update the columns list based on the current data source settings.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> RefreshColumns(ViewModels.Settings viewModel)
  {
    IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

    if (dataSource != null)
    {
      await dataSource.UseSettings(viewModel.DataSourceSettings);

      List<Models.Parameter> parameters = await this.DataViewerManager.ListParameters(this.Context.Module);
      Dictionary<string, object> parameterValues = [];

      foreach (Models.Parameter parameter in parameters.Where(parm => !parm.IsDeleted))
      {
        parameterValues.Add(parameter.Key, parameter.GetParameterValue(this.HttpContext.Request, this.TokenReplacementHandler));
      }

      try
      {
        viewModel.Columns = 
          this.DataViewerManager.MergeColumns
          (
            viewModel.Columns, 
            (await dataSource.Execute(parameterValues))?.Columns,
            true
          );
      }
      catch (Exception ex)
      {
        return BadRequest(ex.Message);
      }
    }

    ModelState.Clear();

    return View("_Columns", await BuildSettingsViewModel(viewModel));
  }

  /// <summary>
  /// Add a new (empty) parameter row to the end of the parameters list.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> AddParameter(ViewModels.Settings viewModel)
  {
    viewModel.Parameters = viewModel.Parameters
      .Append(new())
      .ToList();

    return View("_Parameters", await BuildSettingsViewModel(viewModel));
  }

  /// <summary>
  /// Add a new (empty) header row to the end of the Http headers list.  This is only valid for the WebApi data source.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public ActionResult AddHeader(ViewModels.Settings viewModel)
  {
    DataSources.WebApi.WebApiDataSourceSettings settings = viewModel.DataSourceSettings as DataSources.WebApi.WebApiDataSourceSettings;
    if (settings != null)
    {
      settings.Headers = settings.Headers
        .Append(new())
        .ToList();
    }

    return View("/Extensions/DataViewer/DataSources/WebApi/_Headers.cshtml", settings);
  }

  /// <summary>
  /// Save the module settings.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> SaveSettings(ViewModels.Settings viewModel)
  {
    viewModel.SetSettings(this.Context.Module);

    IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

    await dataSource?.SetSettings(this.Context.Module, viewModel.DataSourceSettings);

    await this.PageModuleManager.SaveSettings(this.Context.Page, this.Context.Module);

    if (viewModel.Parameters != null)
    {
      await this.DataViewerManager.SaveParameters(this.Context.Module, viewModel.Parameters.Where(parameter => !String.IsNullOrEmpty(parameter.Key)).ToList());
    }

    if (viewModel.Columns != null)
    {
      await this.DataViewerManager.SaveColumns(this.Context.Module, viewModel.Columns);
    }

    return Ok();
  }

  /// <summary>
  /// Build or rebuild the settings view model.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  private async Task<ViewModels.Settings> BuildSettingsViewModel(ViewModels.Settings viewModel)
  {
    if (viewModel == null)
    {
      viewModel = new();
      viewModel.GetSettings(this.Context.Module);

      viewModel.Columns = await this.DataViewerManager.ListColumns(this.Context.Module);
      
      viewModel.Parameters = (await this.DataViewerManager.ListParameters(this.Context.Module))
        .Append(new())
        .ToList();
    }

    viewModel.Layouts = [];

    // List viewer layouts.  These can be embedded, or shipped in the install set.  The special NucleusModuleEmbedViewerLayouts target in
    // module.build.targets embeds the files (they are also compiled at build time).
    foreach (IFileInfo file in this.WebHostEnvironment.ContentRootFileProvider.GetDirectoryContents($"{DataViewerManager.DOCUMENT_VIEWER_PATH}ViewerLayouts/")
      .Where(fileInfo => System.IO.Path.GetExtension(fileInfo.Name).Equals(".cshtml", StringComparison.OrdinalIgnoreCase))
      .OrderBy(fileInfo => fileInfo.Name))
    {
      viewModel.Layouts.Add(System.IO.Path.GetFileNameWithoutExtension(file.Name));
    }

    viewModel.DataSourceTypes = this.DataSources.Select(source => new ViewModels.Settings.AvailableDataSourceType
    {
      Name = source.GetType().GetFriendlyName(),
      ClassTypeName = source.GetType().ShortTypeName()
    }).ToList();

    viewModel.SettingsViewData = new(this.ViewData);
    viewModel.SettingsViewData.TemplateInfo.HtmlFieldPrefix = "DataSourceSettings";

    IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

    if (dataSource != null)
    {
      viewModel.DataSourceSettings = await dataSource.GetSettings(this.Context.Module);
      viewModel.SettingsPath = dataSource.SettingsPath;

      // special case: we want to add an new empty header row if the data source is WebApi
      DataSources.WebApi.WebApiDataSourceSettings webApiSettings = viewModel.DataSourceSettings as DataSources.WebApi.WebApiDataSourceSettings;
      if (webApiSettings != null)
      {
        webApiSettings.Headers = webApiSettings.Headers
          .Append(new())
          .ToList();
      }
    }

    viewModel.DataSourceSettingsType = viewModel.DataSourceSettings?.GetType().ShortTypeName();

    return viewModel;
  }
}