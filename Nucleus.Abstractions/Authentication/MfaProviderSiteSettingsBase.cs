using Nucleus.Abstractions.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Nucleus.Abstractions.Authentication;

/// <summary>
/// Base class provider settings for user settings ( move to abstract?) 
/// </summary>
public abstract class MfaProviderSiteSettingsBase
{
  private class SettingsKeys
  {
    public const string SETTING_KEY_TEMPLATE_ENABLED = "mfa:sitesetting:{provider}:enabled";
    public const string SETTING_KEY_TEMPLATE_ENFORCED = "mfa:sitesetting:{provider}:enforced";
  }

  /// <summary>
  /// Gets or sets whether this MFA provider is enabled for the site. 
  /// </summary>
  public Boolean Enabled { get; set; } = false;

  /// <summary>
  /// Gets or sets whether this MFA provider is enforced for the site. If true, users will be required to configure this MFA provider 
  /// before they can log in.
  /// </summary>
  public Boolean Enforced { get; set; } = false;


  private string SETTING_KEY_ENABLED => SettingsKeys.SETTING_KEY_TEMPLATE_ENABLED.Replace("{provider}", this.ProviderName); 

  private string SETTING_KEY_ENFORCED => SettingsKeys.SETTING_KEY_TEMPLATE_ENFORCED.Replace("{provider}", this.ProviderName);

  /// <summary>
  /// Returns a unique name for the MFA provider, which is used as part of the key for provider settings. 
  /// </summary>
  public abstract string ProviderName { get; }

  /// <summary>
  /// Populate this object's property using values from site settings. 
  /// </summary>
  /// <param name="site"></param>
  public virtual void GetSettings(Site site)
  {
    if (TryGetValue(site.SiteSettings, SETTING_KEY_ENABLED, out Boolean enabled))
    {
      this.Enabled = enabled;
    }

    if (TryGetValue(site.SiteSettings, SETTING_KEY_ENFORCED, out Boolean enforced))
    {
      this.Enforced = enforced;
    }
  }

  /// <summary>
  /// Updates the specified site's settings with values from this object's properties.
  /// </summary>
  /// <param name="site">The site whose settings will be updated. This parameter must not be null.</param>
  public virtual void SetSettings(Site site)
  {
    TrySetValue(site.SiteSettings, SETTING_KEY_ENABLED, this.Enabled);
    TrySetValue(site.SiteSettings, SETTING_KEY_ENFORCED, this.Enforced);
  }


  /// <summary>
  /// Adds or replaces the value for the specified key.
  /// </summary>
  /// <param name="settings"></param>
  /// <param name="key"></param>
  /// <param name="value"></param>
  /// <remarks>
  /// We need a private implementation of this function because the Abstractions project cannot reference Nucleus.Extensions as it
  /// would be a circular reference.
  /// </remarks>
  private static void TrySetValue(List<SiteSetting> settings, string key, Boolean? value)
  {
    SiteSetting existing = settings.Where(setting => setting.SettingName == key).FirstOrDefault();
    if (existing != null)
    {
      existing.SettingValue = value.ToString();
    }
    else
    {
      settings.Add(new SiteSetting() { SettingName = key, SettingValue = value.ToString() });
    }
  }

  /// <summary>
  /// Gets the specified value or returns an empty string if the key is not present.
  /// </summary>
  /// <param name="settings"></param>
  /// <param name="key"></param>
  /// <param name="result"></param>
  /// <remarks>
  /// We need a private implementation of this function because the Abstractions project cannot reference Nucleus.Extensions as it
  /// would be a circular reference.
  /// </remarks>
  private Boolean TryGetValue(List<SiteSetting> settings, string key, out Boolean result)
  {
    SiteSetting value = settings.Where(setting => setting.SettingName == key).FirstOrDefault();
    if (value != null)
    {
      Boolean.TryParse(value.SettingValue, out result);
      return true;
    }
    else
    {
      result = default;
      return false;
    }
  }
}
