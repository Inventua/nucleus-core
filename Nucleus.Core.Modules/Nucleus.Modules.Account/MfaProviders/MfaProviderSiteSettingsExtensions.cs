using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using System;

namespace Nucleus.Modules.Account.MfaProviders;

/// <summary>
/// Provides extension methods for managing MFA provider settings for site level configurations.
/// </summary>
internal static class MfaProviderSiteSettingsExtensions
{
  public static string GetSiteSettingValue(this Site site, string settingName)
  {
    if (site.SiteSettings.TryGetValue(settingName, out string value))
    {
      return value;
    }

    return "";
  }

  public static string GetSiteSettingValue(this Site site, string settingName, string defaultValue = "")
  {
    string value = GetSiteSettingValue(site, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : value;
  }

  public static int GetSiteSettingValue(this Site site, string settingName, int defaultValue = 0)
  {
    string value = GetSiteSettingValue(site, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : Convert.ToInt32(value);
  }

  public static string SetSiteSettingValue(this Site site, string settingName)
  {
    if (site.SiteSettings.TryGetValue(settingName, out string value))
    {
      return value;
    }

    return "";
  }

  public static string SetSiteSettingValue(this Site site, string settingName, string defaultValue = "")
  {
    string value = SetSiteSettingValue(site, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : value;
  }

  public static int SetSiteSettingValue(this Site site, string settingName, int defaultValue = 0)
  {
    string value = SetSiteSettingValue(site, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : Convert.ToInt32(value);
  }  
}
