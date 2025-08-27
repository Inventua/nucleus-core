using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Bibliography;
using Newtonsoft.Json.Linq;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.Models;
using Nucleus.Modules.DataViewer.Parsers;

namespace Nucleus.Modules.DataViewer.DataSources.File;

[DisplayName("File")]
public class FileDataSource : IDataSource
{
  public const string SETTINGS_VIEW = "/Extensions/DataViewer/DataSources/File/Settings.cshtml";

  private FileDataSourceSettings Settings { get; set; }

  private Context Context { get; }

  private IFileSystemManager FileSystemManager { get; }

  private ParserFactory ParserFactory { get; }

  public string SettingsPath => SETTINGS_VIEW;

  public FileDataSource(Context context, ParserFactory parserFactory, IFileSystemManager fileSystemManager, FileDataSourceSettings settings)
  {
    this.Context = context;
    this.ParserFactory = parserFactory;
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

  public async Task<Results> Execute(Dictionary<string, object> parameters)
  {
    if (this.Settings.SelectedFile != null && this.Settings.SelectedFile.Id != Guid.Empty)
    {
      using System.IO.Stream input = await this.FileSystemManager.GetFileContents(this.Context.Site, this.Settings.SelectedFile);
      return await this.ParserFactory.GetParser(this.Settings.SelectedFile.GetMIMEType(false))?.Parse(this.Settings.Path, input) ?? new();      
    }

    return new();
  }  
}
