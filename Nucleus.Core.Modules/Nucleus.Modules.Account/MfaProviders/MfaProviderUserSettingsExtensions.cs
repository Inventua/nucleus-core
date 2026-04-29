using Nucleus.Abstractions.Models;
using System;
using System.Linq;

namespace Nucleus.Modules.Account.MfaProviders;

/// <summary>
/// Provides extension methods for managing MFA provider settings for user configurations.
/// </summary>
internal static class MfaProviderUserSettingsExtensions
{ 
  public static string GetUserSettingValue(this UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName)
  {
    return userMfaProviderConfiguration.Settings
      .Where(setting => setting.SettingName == settingName)
      .FirstOrDefault()?.SettingValue;
  }

  public static string GetUserSettingValue(this UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, string defaultValue = "")
  {
    string value = GetUserSettingValue(userMfaProviderConfiguration, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : value;
  }

  public static int GetUserSettingValue(this UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, int defaultValue = 0)
  {
    string value = GetUserSettingValue(userMfaProviderConfiguration, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : Convert.ToInt32(value);
  }

  public static void SetUserSettingValue(this UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, string settingValue)
  {
    UserMfaProviderSetting setting = userMfaProviderConfiguration.Settings
      .Where(setting => setting.SettingName == settingName)
      .FirstOrDefault();

    if (setting != null) { setting.SettingValue = settingValue; }
    else
    {
      userMfaProviderConfiguration.Settings.Add
      (
        new()
        {
          SettingName = settingName,
          SettingValue = settingValue
        }
      );
    }
  }

  public static void SetUserSettingValue(this UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, int settingValue)
  {
    SetUserSettingValue(userMfaProviderConfiguration, settingName, settingValue.ToString());
  }
}
