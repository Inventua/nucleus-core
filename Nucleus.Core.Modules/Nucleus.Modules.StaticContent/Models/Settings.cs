using System;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.StaticContent.Models;

public class Settings
{
  private class ModuleSettingsKeys
  { 
    public const string MODULESETTING_DEFAULT_FILE_ID = "staticcontent:defaultfile:id";
    public const string MODULESETTING_ADD_COPY_BUTTONS = "staticcontent:add-copy-buttons";
    public const string SETTING_TOKEN_REPLACEMENT_ENABLED = "multicontent:token-replacement-enabled";
  }

  public bool TokenReplacementEnabled { get; set; } = false;

  public Guid DefaultFileId { get; set; }

  public Boolean AddCopyButtons { get; set; } = true;

  public void GetSettings(PageModule module)
  {
    this.DefaultFileId = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_DEFAULT_FILE_ID, this.DefaultFileId);
    this.AddCopyButtons = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_ADD_COPY_BUTTONS, this.AddCopyButtons);
    this.TokenReplacementEnabled = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_TOKEN_REPLACEMENT_ENABLED, this.TokenReplacementEnabled);
  }

  public void SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_DEFAULT_FILE_ID, this.DefaultFileId);
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_ADD_COPY_BUTTONS, this.AddCopyButtons);
    module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_TOKEN_REPLACEMENT_ENABLED, this.TokenReplacementEnabled);
  }
}
