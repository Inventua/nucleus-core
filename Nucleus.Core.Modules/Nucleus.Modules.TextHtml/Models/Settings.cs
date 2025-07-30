using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.TextHtml.Models;

public class Settings
{
  private class ModuleSettingsKeys
  {
    public const string SETTING_TOKEN_REPLACEMENT_ENABLED = "texthtml:token-replacement-enabled";
  }

  public bool TokenReplacementEnabled { get; set; } = false;

  public void GetSettings(PageModule module)
  {
    if (module != null)
    {
      this.TokenReplacementEnabled = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_TOKEN_REPLACEMENT_ENABLED, this.TokenReplacementEnabled);
    }
  }

  public void SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_TOKEN_REPLACEMENT_ENABLED, this.TokenReplacementEnabled);
  }
}
