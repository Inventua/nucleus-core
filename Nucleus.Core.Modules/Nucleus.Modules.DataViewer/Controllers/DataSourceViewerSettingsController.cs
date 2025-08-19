using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.DataSources;
using Nucleus.Modules.DataViewer.Models;


namespace Nucleus.Modules.DataViewer.Controllers;
[Extension("DataViewer")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
public class DataViewerSettingsController : Controller
{
  private Context Context { get; }
  private IPageModuleManager PageModuleManager { get; }
  private IEnumerable<IDataSource> DataSources { get; }
  public DataViewerSettingsController(Context Context, IPageModuleManager pageModuleManager, IEnumerable<IDataSource> dataSources)
  {
    this.Context = Context;
    this.PageModuleManager = pageModuleManager;
    this.DataSources = dataSources;
  }

  [HttpGet]
  public ActionResult Settings()
  {
    return View("Settings", BuildSettingsViewModel(null));
  }

  [HttpPost]
  public ActionResult Settings(ViewModels.Settings viewModel)
  {
    return View("Settings", BuildSettingsViewModel(viewModel));
  }

  [HttpPost]
  public ActionResult SelectDataSourceType(ViewModels.Settings viewModel)
  {
    return View("Settings", BuildSettingsViewModel(viewModel));
  }


  [HttpPost]
  public async Task<ActionResult> SaveSettings(ViewModels.Settings viewModel, [FromForm] Dictionary<string, string> dataSourceSettings)
  {
    viewModel.SetSettings(this.Context.Module);

    IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

    PopulateSettings(this.Context.Module, viewModel, dataSourceSettings);
    dataSource?.SetSettings(this.Context.Module, viewModel.DataSourceSettings);

    await this.PageModuleManager.SaveSettings(this.Context.Page, this.Context.Module);

    return Ok();
  }

  private void PopulateSettings(PageModule module, ViewModels.Settings viewModel, Dictionary<string, string> settings)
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

  private ViewModels.Settings BuildSettingsViewModel(ViewModels.Settings viewModel)
  {
    if (viewModel == null)
    {
      viewModel = new();
      viewModel.GetSettings(this.Context.Module);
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