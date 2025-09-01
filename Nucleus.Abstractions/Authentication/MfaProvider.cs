using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Models;

namespace Nucleus.Abstractions.Authentication;

/// <summary>
/// Base class for multi-factor authentication (MFA) providers.
/// </summary>
public abstract class MfaProvider 
{
  /// <summary>
  /// Keys for user MFA configuration settings.
  /// </summary>
  public static class MfaProviderSettingKeys
  {
    /// <summary>
    /// Encrypted secret key
    /// </summary>
    public const string MFA_SETTING_ENCRYPTED_SECRET_KEY = "mfasetting:encrypted-secret-key";

    /// <summary>
    /// Encryption algorithm used to encrypt the secret key.
    /// </summary>
    public const string MFA_SETTING_ENCRYPTION_ALGORITHM = "mfasetting:encryption-algorithm";

    /// <summary>
    /// Number of digits in the one-time password.
    /// </summary>
    public const string MFA_SETTING_DIGITS = "mfasetting:digits";

    /// <summary>
    /// Time period (in seconds) that a one-time password is valid.
    /// </summary>
    public const string MFA_SETTING_PERIOD = "mfasetting:period";
  }


  /// <summary>
  /// Creates a new MFA provider configuration.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <returns></returns>
  public abstract Task<UserMfaProviderConfiguration> CreateConfiguration(Site site, User user);

  /// <summary>
  /// Displays the setup user interface for creating a specified MFA provider configuration.
  /// </summary>
  /// <param name="controller"></param>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<ActionResult> BeginAddConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration);

  /// <summary>
  /// Displays the setup user interface for resetting the specified MFA provider configuration.
  /// </summary>
  /// <param name="controller"></param>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<ActionResult> BeginResetConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration);

  /// <summary>
  /// Displays the setup user interface for the specified MFA provider configuration.
  /// </summary>
  /// <param name="controller"></param>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<ActionResult> BeginCompleteConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration);

  /// <summary>
  /// Begins the challenge process for the MFA provider (often by displaying a challenge user interface), 
  /// typically used to verify a user's identity.
  /// </summary>
  /// <param name="controller"></param>
  /// <param name="returnUrl"></param>
  /// <param name="sessionId"></param>
  /// <returns></returns>
  public abstract Task<ActionResult> BeginChallenge(Controller controller, string returnUrl, Guid sessionId);

  /// <summary>
  /// Verifies the challenge response (often one-time password).
  /// </summary>
  /// <param name="response"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<bool> VerifyResponse(string response, UserMfaProviderConfiguration userMfaProviderConfiguration);

}
