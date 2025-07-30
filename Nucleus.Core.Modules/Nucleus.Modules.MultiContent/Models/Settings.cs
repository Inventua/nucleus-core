using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.MultiContent.ViewModels;

namespace Nucleus.Modules.MultiContent.Models;

public class Settings
{
  private class ModuleSettingsKeys
  {
    public const string SETTING_LAYOUT = "multicontent:layout";

    public const string SETTING_OPENFIRST = "multicontent:openfirst";
    public const string SETTING_RENDERFLUSH = "multicontent:renderflush";
    public const string SETTING_SHOWCONTROLS = "multicontent:showcontrols";
    public const string SETTING_SHOWINDICATORS = "multicontent:showindicators";

    public const string SETTING_SHOWCLOSEBUTTON = "multicontent:showclosebutton";
    public const string SETTING_ALERTSTYLE = "multicontent:alertstyle";
    public const string SETTING_ALIGNMENT = "multicontent:alignment";
    public const string SETTING_ORIENTATION = "multicontent:orientation";
    public const string SETTING_FILL = "multicontent:fill";
    public const string SETTING_JUSTIFY = "multicontent:justify";
    public const string SETTING_ICON = "multicontent:icon";

    public const string SETTING_COLUMNS = "multicontent:columns";
    public const string SETTING_BORDERSTYLE = "multicontent:border-style";
    public const string SETTING_BORDERSIZE = "multicontent:border-size";
    public const string SETTING_PADDINGSIZE = "multicontent:padding-size";

    public const string SETTING_INTERVAL = "multicontent:interval";

    public const string SETTING_TOKEN_REPLACEMENT_ENABLED = "multicontent:token-replacement-enabled";
  }

  public bool TokenReplacementEnabled { get; set; } = false;


  public string Layout { get; set; } = "Carousel";

  public LayoutSettings LayoutSettings { get; set; }

  public void GetSettings(PageModule module)
  {
    this.Layout = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_LAYOUT, this.Layout);
    this.TokenReplacementEnabled = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_TOKEN_REPLACEMENT_ENABLED, this.TokenReplacementEnabled);

    this.LayoutSettings = new();

    this.LayoutSettings.OpenFirst = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_OPENFIRST, true);
    this.LayoutSettings.RenderFlush = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_RENDERFLUSH, false);
    this.LayoutSettings.ShowControls = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_SHOWCONTROLS, true);
    this.LayoutSettings.ShowIndicators = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_SHOWINDICATORS, true);

    this.LayoutSettings.ShowCloseButton = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_SHOWCLOSEBUTTON, false);
    this.LayoutSettings.AlertStyle = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_ALERTSTYLE, "");
    this.LayoutSettings.Orientation = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_ORIENTATION, this.LayoutSettings.Orientation);
    this.LayoutSettings.Alignment = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_ALIGNMENT, this.LayoutSettings.Alignment);
    this.LayoutSettings.Fill = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_FILL, this.LayoutSettings.Fill);
    this.LayoutSettings.Justify = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_JUSTIFY, this.LayoutSettings.Justify);
    this.LayoutSettings.Icon = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_ICON, this.LayoutSettings.Icon);

    this.LayoutSettings.Columns = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_COLUMNS, this.LayoutSettings.Columns);
    this.LayoutSettings.BorderStyle = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_BORDERSTYLE, this.LayoutSettings.BorderStyle);
    this.LayoutSettings.BorderSize = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_BORDERSIZE, this.LayoutSettings.BorderSize);
    this.LayoutSettings.PaddingSize = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_PADDINGSIZE, this.LayoutSettings.PaddingSize);

    this.LayoutSettings.Interval = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_INTERVAL, this.LayoutSettings.Interval);
  }

  public void SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_LAYOUT, this.Layout);
    module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_TOKEN_REPLACEMENT_ENABLED, this.TokenReplacementEnabled);

    if (this.LayoutSettings != null)
    {
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_OPENFIRST, this.LayoutSettings.OpenFirst);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_RENDERFLUSH, this.LayoutSettings.RenderFlush);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_SHOWCONTROLS, this.LayoutSettings.ShowControls);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_SHOWINDICATORS, this.LayoutSettings.ShowIndicators);

      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_SHOWCLOSEBUTTON, this.LayoutSettings.ShowCloseButton);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_ALERTSTYLE, this.LayoutSettings.AlertStyle);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_ALIGNMENT, this.LayoutSettings.Alignment);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_ORIENTATION, this.LayoutSettings.Orientation);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_FILL, this.LayoutSettings.Fill);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_JUSTIFY, this.LayoutSettings.Justify);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_ICON, this.LayoutSettings.Icon);

      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_COLUMNS, this.LayoutSettings.Columns);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_BORDERSTYLE, this.LayoutSettings.BorderStyle);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_BORDERSIZE, this.LayoutSettings.BorderSize);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_PADDINGSIZE, this.LayoutSettings.PaddingSize);

      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_INTERVAL, this.LayoutSettings.Interval);
    }
  }
}
