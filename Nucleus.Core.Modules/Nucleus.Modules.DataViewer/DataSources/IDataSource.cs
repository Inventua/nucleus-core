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

  public IDataSourceSettings GetSettings(PageModule module);

  public void UseSettings(IDataSourceSettings settings);

  public void SetSettings(PageModule module, IDataSourceSettings settings);

  public Task<Models.Results> Execute(Dictionary<string, object> parameters);
}
