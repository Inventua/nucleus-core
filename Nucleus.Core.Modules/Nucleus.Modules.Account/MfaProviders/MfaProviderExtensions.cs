using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using OtpNet;

namespace Nucleus.Modules.Account.MfaProviders;

internal static class MfaProviderExtensions
{
  public static OtpHashMode GetOtpHashMode(string algorithm)
  {
    return algorithm
    switch
    {
      "SHA1" => OtpHashMode.Sha1,
      "SHA256" => OtpHashMode.Sha256,
      "SHA512" => OtpHashMode.Sha512,
      _ => OtpHashMode.Sha1, // Default to SHA1 if not specified
    };
  }

  public static UserMfaProviderSetting AddMfaSetting(string settingName, string settingValue)
  {
    return new UserMfaProviderSetting
    {
      SettingName = settingName,
      SettingValue = settingValue
    };
  }

  public static UserMfaProviderSetting AddMfaSetting(string settingName, int settingValue)
  {
    return AddMfaSetting(settingName, settingValue.ToString());
  }

  public static string GetMfaSettingValue(this UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName)
  {
    return userMfaProviderConfiguration.Settings
      .Where(setting => setting.SettingName == settingName)
      .FirstOrDefault()?.SettingValue;
  }

  public static string GetMfaSettingValue(this UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, string defaultValue = "")
  {
    string value = GetMfaSettingValue(userMfaProviderConfiguration, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : value;
  }

  public static int GetMfaSettingValue(this UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, int defaultValue = 0)
  {
    string value = GetMfaSettingValue(userMfaProviderConfiguration, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : Convert.ToInt32(value);
  }

  public static string GetMfaSiteSettingValue(this Site site, string settingName)
  {
    if (site.SiteSettings.TryGetValue(settingName, out string value))
    {
      return value;
    }

    return "";
  }
  public static string GetMfaSiteSettingValue(this Site site, string settingName, string defaultValue = "")
  {
    //if (site.SiteSettings.TryGetValue(settingName, out string value))
    //{
    //  return value;
    //}

    //return defaultValue;
    string value = GetMfaSiteSettingValue(site, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : value;
  }

  public static int GetMfaSiteSettingValue(this Site site, string settingName, int defaultValue = 0)
  {
    string value = GetMfaSiteSettingValue(site, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : Convert.ToInt32(value);
  }

  public static DateTime GetCorrectDateTime()
  {
    DateTime localDateTime;
    TcpClient client = new TcpClient("pool.ntp.org", 13);

    try
    {
      using (StreamReader streamReader = new StreamReader(client.GetStream()))
      {
        string response = streamReader.ReadToEnd();
        string utcDateTimeString = response.Substring(7, 17);
        localDateTime = DateTime.ParseExact(utcDateTimeString, "yy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
      }
    }
    catch
    {
      localDateTime = DateTime.UtcNow;
    }
    finally
    {
      client.Close();
    }

    return localDateTime;
  }
}
