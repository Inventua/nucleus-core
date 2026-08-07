using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.Models;
using Nucleus.Modules.DataViewer.Parsers;

namespace Nucleus.Modules.DataViewer.DataSources.File;

/// <summary>
/// Data source that retrieves data from a file in the Nucleus file system. Supports CSV, JSON, XML and Excel files.
/// </summary>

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
    await this.Settings.GetSettings(module);

    if (this.Settings.SelectedFile != null && this.Settings.SelectedFile.Id != Guid.Empty)
    {
      try
      {
        this.Settings.SelectedFile = await this.FileSystemManager.GetFile(this.Context.Site, this.Settings.SelectedFile.Id);
      }
      catch (Exception)
      {
        this.Settings.SelectedFile = null;
      }      
    }

    return settings;
  }

  public Task SetSettings(PageModule module, IDataSourceSettings settings)
  {
    (settings as FileDataSourceSettings)?.SetSettings(module);
    return Task.CompletedTask;
  }

  public async Task UseSettings(IDataSourceSettings settings)
  {
    this.Settings = settings as FileDataSourceSettings;

    try
    {
      this.Settings.SelectedFile = await this.FileSystemManager.GetFile(this.Context.Site, this.Settings.SelectedFile.Id);
    }
    catch (Exception)
    {
      this.Settings.SelectedFile = null;
    }
  }

  public async Task<Results> Execute(Dictionary<string, object> parameters)
  {
    if (this.Settings.SelectedFile != null && this.Settings.SelectedFile.Id != Guid.Empty)
    {
      using System.IO.Stream input = await this.FileSystemManager.GetFileContents(this.Context.Site, this.Settings.SelectedFile);

      //return await this.ParserFactory.GetParser(this.Settings.SelectedFile.GetMIMEType(false))?.Parse(this.Settings.Path, input) ?? new();

      // Replaced line above with the following to avoid a null reference exception when the parser is not found.
      Parsers.IParser parser = this.ParserFactory.GetParser(this.Settings.SelectedFile.GetMIMEType(false));
      if (parser != null)
      {
        return await parser?.Parse(this.Settings.Path, input);
      }
      else
      {
        throw new InvalidOperationException($"No parser found for file type '{System.IO.Path.GetExtension(this.Settings.SelectedFile.Name)}'.");
      }
    }

    return new();
  }  
}
