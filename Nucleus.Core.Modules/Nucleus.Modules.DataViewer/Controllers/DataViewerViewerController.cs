using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.Modules.DataViewer.DataSources;
using Nucleus.Modules.DataViewer.Models;

// https://data.melbourne.vic.gov.au/api/v2/catalog/datasets/threatened-plant-living-collection-plan/exports/json
// https://opentdb.com/api.php?amount=3

namespace Nucleus.Modules.DataViewer.Controllers;

/// <summary>
/// Controller for the DataViewer module viewer (as displayed to site visitors).
/// </summary>
[Extension("DataViewer")]
public class DataViewerViewerController : Controller
{
  private IWebHostEnvironment WebHostEnvironment { get; }
  private Context Context { get; }
  private DataViewerManager DataViewerManager { get; }
  private IEnumerable<IDataSource> DataSources { get; }
  private Nucleus.Abstractions.Conversion.ITokenReplacementHandler TokenReplacementHandler { get; }

  private ILogger Logger { get; }

  public DataViewerViewerController(IWebHostEnvironment webHostEnvironment, Context Context, DataViewerManager dataViewerManager, Nucleus.Abstractions.Conversion.ITokenReplacementHandler tokenReplacementHandler, IEnumerable<IDataSource> dataSources, ILogger<DataViewerViewerController> logger)
  {
    this.WebHostEnvironment = webHostEnvironment;
    this.Context = Context;
    this.DataViewerManager = dataViewerManager;
    this.DataSources = dataSources;
    this.TokenReplacementHandler = tokenReplacementHandler;
    this.Logger = logger;
  }

  /// <summary>
  /// Display the DataViewer module.
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Viewer", await BuildViewModel());
  }

  /// <summary>
  /// Build the view model for the DataViewer module by calling the configured Data Source.
  /// </summary>
  /// <returns></returns>
  private async Task<ViewModels.Viewer> BuildViewModel()
  {
    ViewModels.Viewer viewModel = new();

    viewModel.GetSettings(this.Context.Module);

    IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

    if (dataSource != null) 
    {
      await dataSource.GetSettings(this.Context.Module);

      string layoutPath = $"ViewerLayouts/{viewModel.Layout}.cshtml";

      // Check that the selected Viewer Layout file exists, if not, use the default (Table.cshtml)
      IFileInfo layoutFile = this.WebHostEnvironment.ContentRootFileProvider.GetFileInfo($"{DataViewerManager.DOCUMENT_VIEWER_PATH}{layoutPath}");
      if (!layoutFile.Exists)
      {
        layoutPath = $"ViewerLayouts/Table.cshtml";
      }

      viewModel.Layout = layoutPath;

      // get parameters
      Dictionary<string, object> parameterValues = [];

      List<Parameter> parameters = (await this.DataViewerManager.ListParameters(this.Context.Module));

      foreach (Parameter parameter in parameters.Where(parm => !parm.IsDeleted))
      {
        parameterValues.Add(parameter.Key, parameter.GetParameterValue(HttpContext.Request, this.TokenReplacementHandler));
      }

      try
      {
        viewModel.Results = await dataSource.Execute(parameterValues);
        viewModel.Results.Columns = this.DataViewerManager.MergeColumns(await this.DataViewerManager.ListColumns(this.Context.Module), viewModel.Results.Columns, false);
      }
      catch (Exception ex)
      {
        this.Logger.LogError(ex, "Error executing data source '{DataSourceType}' at '{url}'.", viewModel.DataSourceType, Request.Path);
        if (User.IsSiteAdmin(this.Context.Site))
        {
          viewModel.Message = ex.Message;
        }
      }
    }
    else
    {
      viewModel.Layout = $"ViewerLayouts/Table.cshtml";
    }
    
    return viewModel;
  }
}