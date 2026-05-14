using OtpNet;
using System;

namespace Nucleus.Modules.Account.MfaProviders;

/// <summary>
/// Shared TOTP functions.
/// </summary>
internal static class Totp
{
  /// <summary>
  /// Return whether a specified one-time code is valid.
  /// </summary>
  /// <param name="oneTimePassword"></param>
  /// <param name="secretKey"></param>
  /// <param name="algorithm"></param>
  /// <param name="totpDigits"></param>
  /// <param name="totpPeriod"></param>
  /// <param name="previousTimeStepDelay"></param>
  /// <param name="futureTimeStepDelay"></param>
  /// <returns></returns>
  public static Boolean VerifyTOTP(string oneTimePassword, string secretKey, OtpHashMode algorithm, int totpDigits, int totpPeriod, int previousTimeStepDelay, int futureTimeStepDelay)
  {
    byte[] secret = Base32Encoding.ToBytes(Base32Encode(secretKey));

    OtpNet.Totp totp = new(secret, step: totpPeriod, mode: algorithm, totpSize: totpDigits);

    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

    return totp.VerifyTotp(oneTimePassword ?? "", out long timeWindowUsed, window);
  }

  /// <summary>
  /// Gets a Base-32 encoded version of the specified key.
  /// </summary>
  /// <param name="key"></param>
  /// <returns></returns>
  private static string Base32Encode(string key)
  {
    return OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(key));
  }

  /// <summary>
  /// Generate a one-time-code.
  /// </summary>
  /// <param name="secretKey"></param>
  /// <param name="algorithm"></param>
  /// <param name="totpDigits"></param>
  /// <param name="totpPeriod"></param>
  /// <param name="previousTimeStepDelay"></param>
  /// <param name="futureTimeStepDelay"></param>
  /// <returns></returns>
  public static string GetTotp(string secretKey, OtpHashMode algorithm, int totpDigits, int totpPeriod, int previousTimeStepDelay, int futureTimeStepDelay)
  {
    byte[] secret = Base32Encoding.ToBytes(Base32Encode(secretKey));

    OtpNet.Totp totp = new(secret, step: totpPeriod, mode: algorithm, totpSize: totpDigits);
    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

    // Compute the current TOTP value
    return totp.ComputeTotp(); 
  }
}
