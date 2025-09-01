using System;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Mail;

namespace Nucleus.Extensions.TwilioSms;

/// <summary>
/// Settings for the TwilioSms service.
/// </summary>
public class TwilioSmsOptions : ISmsSettings
{
  /// <summary>
  /// Configuration file section path for TwilioSms options.
  /// </summary>
  public const string Section = "Nucleus:Mail:TwilioSmsMailOptions";

  public const string UNCHANGED_AUTH_CODE_UNCHANGED = "#$UNCHANGED";

  private static class TwilioSmsMailSettingKeys
  {
    public const string TWILIOSMS_SENDER = "sms:twiliosms:sender";
    public const string TWILIOSMS_ACCOUNT_SID = "sms:twiliosms:account_sid";
    public const string TWILIOSMS_AUTH_TOKEN = "sms:twiliosms:auth_token";
  }

  /// <summary>
  /// Twilio Account Sid
  /// </summary>
  public string AccountSid { get; set; }


  /// <summary>
  /// Twilio authentication token
  /// </summary>
  public string AuthToken { get; set; }

  /// <summary>
  /// Mail sender name (sms address)
  /// </summary>
  public string Sender { get; set; }

  public void GetSettings(Site site)
  {
    if (site.SiteSettings.TryGetValue(TwilioSmsMailSettingKeys.TWILIOSMS_ACCOUNT_SID, out string sid))
    {
      this.AccountSid = sid;
    }

    if (site.SiteSettings.TryGetValue(TwilioSmsMailSettingKeys.TWILIOSMS_AUTH_TOKEN, out string token))
    {
      this.AuthToken = Decrypt(site, token);
    }

    if (site.SiteSettings.TryGetValue(TwilioSmsMailSettingKeys.TWILIOSMS_SENDER, out string sender))
    {
      this.Sender = sender;
    }
  }

  public void SetSettings(Site site)
  {
    site.SiteSettings.TrySetValue(TwilioSmsMailSettingKeys.TWILIOSMS_ACCOUNT_SID, this.AccountSid);

    if (this.AuthToken != UNCHANGED_AUTH_CODE_UNCHANGED)
    {
      site.SiteSettings.TrySetValue(TwilioSmsMailSettingKeys.TWILIOSMS_AUTH_TOKEN, Encrypt(site, this.AuthToken));
    }
   
    site.SiteSettings.TrySetValue(TwilioSmsMailSettingKeys.TWILIOSMS_SENDER, this.Sender);
  }

  /// <summary>
  /// Encrypt and encode a value and return the result.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="value"></param>
  /// <returns></returns>
  private static string Encrypt(Site site, string value)
  {
    if (String.IsNullOrEmpty(value))
    {
      return null;
    }

    // Convert string to byte array
    byte[] bytesIn = System.Text.Encoding.UTF8.GetBytes(value);

    // Preparing the memory stream for encrypted string.
    System.IO.MemoryStream msOut = new();

    // Create the ICryptoTransform instance.
    System.Security.Cryptography.Aes aes = System.Security.Cryptography.Aes.Create();
    aes.Key = site.Id.ToByteArray();
    aes.IV = site.Id.ToByteArray();

    // Create the CryptoStream instance.
    System.Security.Cryptography.CryptoStream cryptStream = new(msOut, aes.CreateEncryptor(aes.Key, aes.IV), System.Security.Cryptography.CryptoStreamMode.Write);

    // Encoding.
    cryptStream.Write(bytesIn, 0, bytesIn.Length);
    cryptStream.FlushFinalBlock();

    // Get the encrypted byte array.
    byte[] bytesOut = msOut.ToArray();

    cryptStream.Close();
    msOut.Close();

    // Convert to string and return result value
    return System.Convert.ToBase64String(bytesOut);
  }

  /// <summary>
  /// Encrypt and encode a value and return the result.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="encryptedValue"></param>
  /// <returns></returns>
  private static string Decrypt(Site site, string encryptedValue)
  {
    if (String.IsNullOrEmpty(encryptedValue))
    {
      return null;
    }

    // Convert string to byte array
    byte[] bytesIn = System.Convert.FromBase64String(encryptedValue);

    // Preparing the memory stream for encrypted string.
    System.IO.MemoryStream msOut = new();

    // Create the ICryptoTransform instance.
    System.Security.Cryptography.Aes aes = System.Security.Cryptography.Aes.Create();
    aes.Key = site.Id.ToByteArray();
    aes.IV = site.Id.ToByteArray();

    // Create the CryptoStream instance.
    System.Security.Cryptography.CryptoStream cryptStream = new(msOut, aes.CreateDecryptor(aes.Key, aes.IV), System.Security.Cryptography.CryptoStreamMode.Write);

    // Encoding.
    cryptStream.Write(bytesIn, 0, bytesIn.Length);
    cryptStream.FlushFinalBlock();

    // Get the encrypted byte array.
    byte[] bytesOut = msOut.ToArray();

    cryptStream.Close();
    msOut.Close();

    // Convert to string and return result value
    return System.Text.Encoding.UTF8.GetString(bytesOut);
  }
}
