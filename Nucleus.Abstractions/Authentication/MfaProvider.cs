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
    /// Selected MFA provider typename.
    /// </summary>
    public const string MFA_SETTING_MFAPROVIDER_TYPENAME = "mfasetting:mfaprovider";

    /// <summary>
    /// Flag used to indicate that MFA is enabled for the site.
    /// </summary>
    public const string MFA_SETTING_ENABLED = "mfasetting:enabled";

    /// <summary>
    /// Flag used to indicate that MFA is enabled for the site.
    /// </summary>
    public const string MFA_SETTING_ENFORCED = "mfasetting:enforced";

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

    /// <summary>
    /// Number of previous time steps to allow when verifying a one-time password.
    /// </summary>
    public const string MFA_SETTING_PREVIOUS_TIMESTEP_DELAY = "mfasetting:previous-timestep-delay";

    /// <summary>
    /// Number of future time steps to allow when verifying a one-time password.
    /// </summary>
    public const string MFA_SETTING_FUTURE_TIMESTEP_DELAY = "mfasetting:future-timestep-delay";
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

  ///// <summary>
  ///// Completes the process for the specified MFA provider configuration.
  ///// </summary>
  ///// <param name="controller"></param>
  ///// <param name="site"></param>
  ///// <param name="user"></param>
  ///// <param name="userMfaProviderConfiguration"></param>
  ///// <returns></returns>
  //public abstract Task<ActionResult> CompleteConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration);

  /// <summary>
  /// Begins the challenge process for the MFA provider (often by displaying a challenge user interface), 
  /// typically used to verify a user's identity.
  /// </summary>
  /// <param name="controller"></param>
  /// <param name="site"></param>
  /// <param name="returnUrl"></param>
  /// <param name="sessionId"></param>
  /// <param name="user"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<ActionResult> BeginChallenge(Controller controller, Site site, string returnUrl, User user, Guid sessionId, UserMfaProviderConfiguration userMfaProviderConfiguration);

  /// <summary>
  /// Completes the process for the specified MFA provider configuration.
  /// </summary>
  /// <param name="controller"></param>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <param name="requestArgs"></param>
  /// <returns></returns>
  public abstract Task<UserMfaProviderConfiguration> ProcessRequest(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration, Dictionary<string, string> requestArgs);

  /// <summary>
  /// Verifies the challenge response (often one-time password).
  /// </summary>
  /// <param name="site"></param>
  /// <param name="response"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<bool> VerifyResponse(Site site, string response, UserMfaProviderConfiguration userMfaProviderConfiguration);

  /// <summary>
  /// Verifies the challenge response (often one-time password).
  /// </summary>
  /// <param name="controller"></param>
  /// <param name="site"></param>
  /// <param name="response"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<ActionResult> VerifyResponse(Controller controller, Site site, string response, UserMfaProviderConfiguration userMfaProviderConfiguration);

  /// <summary>
  /// Generates the challenge response (often one-time password).
  /// </summary>
  /// <param name="site"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<String> GetResponse(Site site, UserMfaProviderConfiguration userMfaProviderConfiguration);

  /////// <summary>
  /////// Returns the name of the view used to display provider-specific settings for site management.
  /////// </summary>
  /////// <returns></returns>
  ////public abstract string SiteSettingsView();
}