using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataSources;

public interface IDataSource
{
  public string SettingsPath { get; }

  public Task<IDataSourceSettings> GetSettings(PageModule module);

  public Task UseSettings(IDataSourceSettings settings);

  public Task SetSettings(PageModule module, IDataSourceSettings settings);

  public Task<Models.Results> Execute(Dictionary<string, object> parameters);
}
