using OtpNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders;

internal static class Totp
{
  public static Boolean VerifyTOTP(string oneTimePassword, string secretKey, OtpHashMode algorithm, int totpDigits, int totpPeriod, int previousTimeStepDelay, int futureTimeStepDelay)
  {
    byte[] secret = Base32Encoding.ToBytes(Base32Encode(secretKey));

    OtpNet.Totp totp = new(secret, step: totpPeriod, mode: algorithm, totpSize: totpDigits);

    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

    return totp.VerifyTotp(oneTimePassword ?? "", out long timeWindowUsed, window);
  }


  private static string Base32Encode(string key)
  {
    return OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(key));
  }


  public static string GetTotp(string secretKey, OtpHashMode algorithm, int totpDigits, int totpPeriod, int previousTimeStepDelay, int futureTimeStepDelay)
  {
    byte[] secret = Base32Encoding.ToBytes(Base32Encode(secretKey));

    OtpNet.Totp totp = new(secret, step: totpPeriod, mode: algorithm, totpSize: totpDigits);
    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

    // Compute the current TOTP value
    return totp.ComputeTotp(); 
  }
}
