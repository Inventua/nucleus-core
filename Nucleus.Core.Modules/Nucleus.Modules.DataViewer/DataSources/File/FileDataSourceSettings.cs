using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.DataViewer.DataSources.File;

public class FileDataSourceSettings : IDataSourceSettings
{
  private static class SettingKeys
  {
    public const string FILE_ID = "file:id";
  }

  
  public Nucleus.Abstractions.Models.FileSystem.File SelectedFile { get; set; }

  public Task GetSettings(PageModule module)
  {
    Guid fileId = module.ModuleSettings.Get(SettingKeys.FILE_ID, Guid.Empty);
    this.SelectedFile = new() { Id = fileId };
    return Task.CompletedTask;
  }

  public Task SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(SettingKeys.FILE_ID, this.SelectedFile?.Id);
    return Task.CompletedTask;
  }
}
