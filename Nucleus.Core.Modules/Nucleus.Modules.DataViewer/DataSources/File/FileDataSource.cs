using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Modules.DataViewer.Models;

namespace Nucleus.Modules.DataViewer.DataSources.File;

[DisplayName("File")]
public class FileDataSource : IDataSource
{
  public const string SETTINGS_VIEW = "/Extensions/DataViewer/DataSources/File/Settings.cshtml";

  private FileDataSourceSettings Settings { get; set; }


  private Context Context { get; }

  private IFileSystemManager FileSystemManager { get; }

  public string SettingsPath => SETTINGS_VIEW;

  public FileDataSource(Context context, IFileSystemManager fileSystemManager, FileDataSourceSettings settings)
  {
    this.Context = context;
    this.FileSystemManager = fileSystemManager;
    this.Settings = settings;
  } 

  public async Task<IDataSourceSettings> GetSettings(PageModule module)
  {
    FileDataSourceSettings settings = this.Settings;
    await settings.GetSettings(module);

    if (settings.SelectedFile != null && settings.SelectedFile.Id != Guid.Empty)
    {
      settings.SelectedFile = await this.FileSystemManager.GetFile(this.Context.Site, settings.SelectedFile.Id);
    }

    return settings;
  }

  public Task SetSettings(PageModule module, IDataSourceSettings settings)
  {
    (settings as FileDataSourceSettings)?.SetSettings(module);
    return Task.CompletedTask;
  }

  public Task UseSettings(IDataSourceSettings settings)
  {
    this.Settings = settings as FileDataSourceSettings;
    return Task.CompletedTask;
  }

  public Task<Results> Execute(Dictionary<string, object> parameters)
  {

    return Task.FromResult( new Results());
  }
}
