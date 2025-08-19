using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.Modules.DataViewer.DataSources;
using Nucleus.Modules.DataViewer.Models;

// https://data.melbourne.vic.gov.au/api/v2/catalog/datasets/threatened-plant-living-collection-plan/exports/json
// https://opentdb.com/api.php?amount=3

namespace Nucleus.Modules.DataViewer.Controllers;
[Extension("DataViewer")]
public class DataViewerViewerController : Controller
{
  private Context Context { get; }
  private IPageModuleManager PageModuleManager { get; }
  private IEnumerable<IDataSource> DataSources { get; }
  private ILogger Logger { get; }

  public DataViewerViewerController(Context Context, IPageModuleManager pageModuleManager, IEnumerable<IDataSource> dataSources, ILogger<DataViewerViewerController> logger)
  {
    this.Context = Context;
    this.PageModuleManager = pageModuleManager;
    this.DataSources = dataSources;
    this.Logger = logger;
  }

  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Viewer", await BuildViewModel());
  }

  private async Task<ViewModels.Viewer> BuildViewModel()
  {
    ViewModels.Viewer viewModel = new();

    viewModel.GetSettings(this.Context.Module);

    IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

    if (dataSource != null) 
    {
      dataSource.GetSettings(this.Context.Module);

      try
      {
        viewModel.Results = await dataSource.Execute(null);
      }
      catch (Exception ex)
      {
        this.Logger.LogError(ex, "Error executing data source '{DataSourceType}' for module '{ModuleId}' at '{url}'.", viewModel.DataSourceType, this.Context.Module.Id, Request);
        if (User.IsSiteAdmin(this.Context.Site))
        {
          viewModel.Message = ex.Message;
        }
      }
    }
    


    return viewModel;
  }
}