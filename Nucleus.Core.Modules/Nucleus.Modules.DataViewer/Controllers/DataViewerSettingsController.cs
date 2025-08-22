using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.DataSources;


namespace Nucleus.Modules.DataViewer.Controllers;
[Extension("DataViewer")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
public class DataViewerSettingsController : Controller
{
  private Context Context { get; }
  private IPageModuleManager PageModuleManager { get; }
  private IEnumerable<IDataSource> DataSources { get; }


  private DataViewerManager DataViewerManager { get; }

  private ILogger Logger { get; }

  public DataViewerSettingsController(Context Context, IPageModuleManager pageModuleManager, IEnumerable<IDataSource> dataSources, DataViewerManager dataViewerManager, ILogger<DataViewerSettingsController> logger)
  {
    this.Context = Context;
    this.PageModuleManager = pageModuleManager;
    this.DataViewerManager = dataViewerManager;
    this.DataSources = dataSources;
    this.Logger = logger;
  }

  [HttpGet]
  public async Task<ActionResult> Settings()
  {
    return View("Settings", await BuildSettingsViewModel(null));
  }

  [HttpPost]
  public async Task<ActionResult> Settings(ViewModels.Settings viewModel)
  {
    return View("Settings", await BuildSettingsViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> SelectDataSourceType(ViewModels.Settings viewModel)
  {
    return View("Settings", await BuildSettingsViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> RefreshColumns(ViewModels.Settings viewModel, [FromForm] Dictionary<string, string> dataSourceSettings)
  {
    IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

    if (dataSource != null)
    {
      PopulateSettings(viewModel, dataSourceSettings);
      dataSource.UseSettings(viewModel.DataSourceSettings);

      List<Models.Parameter> parameters = await this.DataViewerManager.ListParameters(this.Context.Module);
      Dictionary<string, object> parameterValues = [];

      foreach (Models.Parameter parameter in parameters)
      {
        parameterValues.Add(parameter.Key, parameter.GetValue());
      }

      try
      {
        viewModel.Columns = 
          this.DataViewerManager.MergeColumns
          (
            viewModel.Columns, 
            (await dataSource.Execute(parameterValues))?.Columns
          );
      }
      catch (Exception ex)
      {
        return BadRequest(ex.Message);
      }
    }

    return View("Settings", await BuildSettingsViewModel(viewModel));
  }

  [HttpPost]
  public ActionResult AddParameter(ViewModels.Settings viewModel)
  {
    viewModel.Parameters = viewModel.Parameters
      .Append(new())
      .ToList();

    return View("Settings", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> SaveSettings(ViewModels.Settings viewModel, [FromForm] Dictionary<string, string> dataSourceSettings)
  {
    viewModel.SetSettings(this.Context.Module);

    IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

    PopulateSettings(viewModel, dataSourceSettings);
    dataSource?.SetSettings(this.Context.Module, viewModel.DataSourceSettings);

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

  private void PopulateSettings(ViewModels.Settings viewModel, Dictionary<string, string> settings)
  {
    IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

    if (dataSource != null)
    {
      IDataSourceSettings dataSourceSettings = dataSource.GetSettings(this.Context.Module);

      foreach (KeyValuePair<string, string> value in settings)
      {
        System.Reflection.PropertyInfo prop = dataSourceSettings.GetType().GetProperty(value.Key);
        if (prop != null)
        {
          if (prop.PropertyType.IsEnum)
          {
            prop.SetValue(dataSourceSettings, System.Enum.Parse(prop.PropertyType, value.Value));
          }
          else
          {
            prop.SetValue(dataSourceSettings, Convert.ChangeType(value.Value, prop.PropertyType));
          }
        }
      }

      viewModel.DataSourceSettings = dataSourceSettings;
    }
  }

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
      viewModel.DataSourceSettings = dataSource.GetSettings(this.Context.Module);

      viewModel.SettingsPath = dataSource.SettingsPath;
      viewModel.DataSourceSettings = dataSource.GetSettings(this.Context.Module);
    }

    return viewModel;
  }
}