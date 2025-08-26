using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Modules.DataViewer.Controllers;

namespace Nucleus.Modules.DataViewer.DataSources.File;

[Extension("DataViewer")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
public class FileSettingsDataSourceController : Controller
{
  private IEnumerable<IDataSource> DataSources { get; }

  private Context Context { get; }

  private IFileSystemManager FileSystemManager { get; }

  public FileSettingsDataSourceController(Context context, IEnumerable<IDataSource> dataSources, IFileSystemManager fileSystemManager)
  {
    this.Context = context;
    this.DataSources = dataSources;
    this.FileSystemManager = fileSystemManager;
  }

  [HttpPost]
  public async Task<ActionResult> Select(ViewModels.Settings viewModel)
  {
    //await DataViewerSettingsController.PopulateSettings(this.Context.Module, this.DataSources, viewModel, dataSourceSettings);
    FileDataSourceSettings settings = viewModel.DataSourceSettings as FileDataSourceSettings;
   
    settings.SelectedFile = await this.FileSystemManager.RefreshProperties(this.Context.Site, settings.SelectedFile);

    ViewData.TemplateInfo.HtmlFieldPrefix = "DataSourceSettings";
    return View(FileDataSource.SETTINGS_VIEW, settings);
  }

  [HttpPost]
  public ActionResult SelectAnother(ViewModels.Settings viewModel)
  {
    //await DataViewerSettingsController.PopulateSettings(this.Context.Module, this.DataSources, viewModel, dataSourceSettings);
    FileDataSourceSettings settings = viewModel.DataSourceSettings as FileDataSourceSettings;

    settings.SelectedFile.ClearSelection();

    ViewData.TemplateInfo.HtmlFieldPrefix = "DataSourceSettings";
    return View(FileDataSource.SETTINGS_VIEW, settings);
  }

  [HttpPost]
  public async Task<ActionResult> UploadFile(ViewModels.Settings viewModel, [FromForm] IFormFile mediaFile)
  {
    if (mediaFile != null)
    {
      //await DataViewerSettingsController.PopulateSettings(this.Context.Module, this.DataSources, viewModel, dataSourceSettings);
      FileDataSourceSettings settings = viewModel.DataSourceSettings as FileDataSourceSettings;

      settings.SelectedFile.Parent = await this.FileSystemManager.GetFolder(this.Context.Site, settings.SelectedFile.Parent.Id);
      using (System.IO.Stream fileStream = mediaFile.OpenReadStream())
      {
        settings.SelectedFile = await this.FileSystemManager.SaveFile(this.Context.Site, settings.SelectedFile.Provider, settings.SelectedFile.Parent.Path, mediaFile.FileName, fileStream, false);
      }

      ViewData.TemplateInfo.HtmlFieldPrefix = "DataSourceSettings";
      return View(FileDataSource.SETTINGS_VIEW, settings);
    }
    else
    {
      return BadRequest();
    }
  }
}
