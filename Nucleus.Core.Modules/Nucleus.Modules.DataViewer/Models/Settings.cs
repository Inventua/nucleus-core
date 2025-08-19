using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.DataViewer.Models;
public class Settings
{
  private class SettingsKeys
  {
    public const string MODULESETTING_DATA_SOURCE_TYPE = "DataViewer:datasource-type";
  }

  public string DataSourceType { get; set; }

  public void GetSettings(PageModule module)
  {
    this.DataSourceType = module.ModuleSettings.Get(SettingsKeys.MODULESETTING_DATA_SOURCE_TYPE, this.DataSourceType);
  }

  public void SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(SettingsKeys.MODULESETTING_DATA_SOURCE_TYPE, this.DataSourceType);
  }
}

