using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Models;

namespace Nucleus.Abstractions.Authentication;

/// <summary>
/// Base class for multi-factor authentication (MFA) providers.
/// </summary>
public interface IMfaProvider
{
  /// <summary>
  /// Creates a new instance of the site settings for the MFA provider.
  /// </summary>
  /// <returns></returns>
  public abstract Task<MfaProviderSiteSettingsBase> CreateSiteSettings();

  /// <summary>
  /// Creates a new instance of the user settings for the MFA provider.
  /// </summary>
  /// <returns></returns>
  public abstract Task<MfaProviderUserSettingsBase> CreateUserSettings();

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
  /// <param name="site"></param>
  /// <param name="returnUrl"></param>
  /// <param name="sessionId"></param>
  /// <param name="user"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<ActionResult> BeginChallenge(Controller controller, Site site, User user, Guid sessionId, UserMfaProviderConfiguration userMfaProviderConfiguration, string returnUrl);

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

  /// <summary>
  /// Returns the name of the view used to display provider-specific settings for the site.
  /// </summary>
  /// <returns></returns>
  public abstract string SiteSettingsView();
}