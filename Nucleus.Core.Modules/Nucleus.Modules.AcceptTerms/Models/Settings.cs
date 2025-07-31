using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.AcceptTerms.Models
{
  public class Settings
  {
    private class ModuleSettingsKeys
    {
      public const string SETTING_TITLE = "acceptterms:title";
      public const string SETTING_AGREEMENT_BODY = "acceptterms:agreementbody";
      public const string SETTING_ACCEPTTEXT = "acceptterms:accepttext";
      public const string SETTING_CANCELTEXT = "acceptterms:canceltext";
      public const string SETTING_EFFECTIVEDATE = "acceptterms:effectivedate";
      public const string SETTINGS_TOKEN_REPLACEMENT_ENABLED = "acceptterms:token-replacement-enabled";
    }

    public string Title { get; set; }

    public Content AgreementBody { get; set; }

    public string AcceptText { get; set; } = "Accept";

    public string CancelText { get; set; } = "Cancel";

    public bool TokenReplacementEnabled { get; set; } = false;

    public DateTime? EffectiveDate { get; set; }

    public void GetSettings(PageModule module, TimeZoneInfo userTimeZoneInfo)
    {
      this.Title = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_TITLE, this.Title);
      this.AcceptText = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_ACCEPTTEXT, this.AcceptText);
      this.CancelText = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_CANCELTEXT, this.CancelText);
      this.TokenReplacementEnabled = module.ModuleSettings.Get(ModuleSettingsKeys.SETTINGS_TOKEN_REPLACEMENT_ENABLED, this.TokenReplacementEnabled);

      DateTime? effectiveDateUtc = module.ModuleSettings.Get(ModuleSettingsKeys.SETTING_EFFECTIVEDATE, (DateTime?)null);
     
      if (effectiveDateUtc.HasValue)
      {
        this.EffectiveDate = System.TimeZoneInfo.ConvertTimeFromUtc(effectiveDateUtc.Value, userTimeZoneInfo);
      }
      else
      {
        this.EffectiveDate = null;
      }
    }

    public void SetSettings(PageModule module, TimeZoneInfo userTimeZoneInfo)
    {
      DateTime? effectiveDateUtc = (this.EffectiveDate.HasValue ? System.TimeZoneInfo.ConvertTimeToUtc(this.EffectiveDate.Value, userTimeZoneInfo) : (DateTime?)null);

      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_TITLE, this.Title);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_ACCEPTTEXT, this.AcceptText);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_CANCELTEXT, this.CancelText);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTING_EFFECTIVEDATE, effectiveDateUtc);
      module.ModuleSettings.Set(ModuleSettingsKeys.SETTINGS_TOKEN_REPLACEMENT_ENABLED, this.TokenReplacementEnabled);
    }
  }
}
