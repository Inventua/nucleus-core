using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Extensions.SharePointFileSystemProvider.Models;
public class Settings
{
  private class SettingsKeys
  {
    public const string MODULESETTING_TITLE = "sharepointfilesystemprovider:title";
  }

  public string Title { get; set; }

  public void GetSettings(PageModule module)
  {
    this.Title = module.ModuleSettings.Get(SettingsKeys.MODULESETTING_TITLE, this.Title);
  }

  public void SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(SettingsKeys.MODULESETTING_TITLE, this.Title);
  }
}

