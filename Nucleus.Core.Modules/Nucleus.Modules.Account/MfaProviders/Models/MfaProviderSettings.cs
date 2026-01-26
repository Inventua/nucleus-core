using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.Account.MfaProviders.Models;

/// <summary>
/// Base class provider settings for user settings ( move to abstract?) 
/// </summary>
public class MfaProviderSettings
{
  public static readonly string DEFAULT_MFAPROVIDER = typeof(MfaProviders.AuthenticatorApp.AuthenticatorAppMfaProvider).FullName;

  public Boolean MfaEnabled { get; set; } = false;
  public Boolean MfaEnforced { get; set; } = false;
  
  public EncryptionAlgorithms EncryptionAlgorithm { get; set; } //= EncryptionAlgorithms.SHA1;
  public int PreviousTimeStepDelay { get; set; } = 1;
  public int FutureTimeStepDelay { get; set; } = 1;

  public enum EncryptionAlgorithms
  {
    SHA1,
    SHA256,
    SHA512
  }


  public virtual void GetSettings(Site site)
  {
    if (site.SiteSettings.TryGetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENABLED, out Boolean mfaEnabled))
    {
      this.MfaEnabled = mfaEnabled;
    }

    if (site.SiteSettings.TryGetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENFORCED, out Boolean mfaEnforced))
    {
      this.MfaEnforced = mfaEnforced;
    }

    if (site.SiteSettings.TryGetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM, out string encryptionAlgorithm))
    {
      if (Enum.TryParse<EncryptionAlgorithms>(encryptionAlgorithm, out EncryptionAlgorithms encryptionAlgorithmEnum))
      {
        this.EncryptionAlgorithm = encryptionAlgorithmEnum;
      }
    }

    if (site.SiteSettings.TryGetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_PREVIOUS_TIMESTEP_DELAY, out int previousTimeStepDelay))
    {
      this.PreviousTimeStepDelay = previousTimeStepDelay;
    }

    if (site.SiteSettings.TryGetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_FUTURE_TIMESTEP_DELAY, out int futureTimeStepDelay))
    {
      this.FutureTimeStepDelay = futureTimeStepDelay;
    }
  }

  public virtual void SetSettings(Site site)
  {
    site.SiteSettings.TrySetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENABLED, this.MfaEnabled.ToString());
    site.SiteSettings.TrySetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENFORCED, this.MfaEnforced.ToString());
    site.SiteSettings.TrySetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM, this.EncryptionAlgorithm.ToString());
    site.SiteSettings.TrySetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_PREVIOUS_TIMESTEP_DELAY, this.PreviousTimeStepDelay);
    site.SiteSettings.TrySetValue(Abstractions.Authentication.MfaProvider.MfaProviderSettingKeys.MFA_SETTING_FUTURE_TIMESTEP_DELAY, this.FutureTimeStepDelay);
  }

  public virtual string SiteSettingsView() => $"~/Extensions/Account/Views/MfaProvider/_AuthenticatorAppSettings.cshtml";

  public static string GetMfaProviderTypeName(Site site)
  {
    if (site.SiteSettings.TryGetValue(MfaProvider.MfaProviderSettingKeys.MFA_SETTING_MFAPROVIDER_TYPENAME, out string providerTypeName))
    {
      return providerTypeName;
    }
    else
    {
      return DEFAULT_MFAPROVIDER;
    }
  }

}
