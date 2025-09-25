using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataSources.File;

/// <summary>
/// Controller for handling file selection and upload in the File datasource settings partial view.
/// </summary>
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
    FileDataSourceSettings settings = viewModel.DataSourceSettings as FileDataSourceSettings;
   
    settings.SelectedFile = await this.FileSystemManager.RefreshProperties(this.Context.Site, settings.SelectedFile);

    ModelState.Clear();
    ViewData.TemplateInfo.HtmlFieldPrefix = "DataSourceSettings";
    return View(FileDataSource.SETTINGS_VIEW, settings);
  }

  [HttpPost]
  public ActionResult SelectAnother(ViewModels.Settings viewModel)
  {
    FileDataSourceSettings settings = viewModel.DataSourceSettings as FileDataSourceSettings;

    settings.SelectedFile.ClearSelection();

    ModelState.Clear();
    ViewData.TemplateInfo.HtmlFieldPrefix = "DataSourceSettings";
    return View(FileDataSource.SETTINGS_VIEW, settings);
  }

  [HttpPost]
  public async Task<ActionResult> UploadFile(ViewModels.Settings viewModel, [FromForm] IFormFile mediaFile)
  {
    if (mediaFile != null)
    {
      FileDataSourceSettings settings = viewModel.DataSourceSettings as FileDataSourceSettings;

      settings.SelectedFile.Parent = await this.FileSystemManager.GetFolder(this.Context.Site, settings.SelectedFile.Parent.Id);
      using (System.IO.Stream fileStream = mediaFile.OpenReadStream())
      {
        settings.SelectedFile = await this.FileSystemManager.SaveFile(this.Context.Site, settings.SelectedFile.Provider, settings.SelectedFile.Parent.Path, mediaFile.FileName, fileStream, false);
      }

      ModelState.Clear();
      ViewData.TemplateInfo.HtmlFieldPrefix = "DataSourceSettings";
      return View(FileDataSource.SETTINGS_VIEW, settings);
    }
    else
    {
      return BadRequest();
    }
  }
}
