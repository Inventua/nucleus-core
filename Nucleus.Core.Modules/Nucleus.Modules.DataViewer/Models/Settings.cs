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
    public const string MODULESETTING_DATA_SOURCE_TYPE = "dataviewer:datasource-type";
    public const string MODULESETTING_LAYOUT = "dataviewer:layout";
  }

  public string DataSourceType { get; set; }
  public string Layout { get; set; }

  public void GetSettings(PageModule module)
  {
    this.DataSourceType = module.ModuleSettings.Get(SettingsKeys.MODULESETTING_DATA_SOURCE_TYPE, this.DataSourceType);
    this.Layout = module.ModuleSettings.Get(SettingsKeys.MODULESETTING_LAYOUT, this.Layout);
  }

  public void SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(SettingsKeys.MODULESETTING_DATA_SOURCE_TYPE, this.DataSourceType);
    module.ModuleSettings.Set(SettingsKeys.MODULESETTING_LAYOUT, this.Layout);
  }
}

