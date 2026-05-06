using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Models;
using System;
using System.Threading.Tasks;

namespace Nucleus.Abstractions.Authentication;

/// <summary>
/// Base class for multi-factor authentication (MFA) providers.
/// </summary>
public interface IMfaProvider
{
  /// <summary>
  /// Returns the path/name of the view used to display provider-specific settings for the site.
  /// </summary>
  /// <returns></returns>
  public abstract string SiteSettingsView();

  /// <summary>
  /// Creates a new instance of the site settings for the MFA provider and populate it from site settings.
  /// </summary>
  /// <returns></returns>
  public abstract Task<MfaProviderSiteSettings> GetSiteSettings(Site site);

  /// <summary>
  /// Creates a new instance of the user settings for the MFA provide and populate values from <paramref name="userMfaProviderConfiguration"/>.
  /// </summary>
  /// <param name="userMfaProviderConfiguration">The user MFA provider configuration rows from the database to populate the settings from.</param>
  /// <returns></returns>
  public abstract Task<MfaProviderUserSettings> GetUserSettings(UserMfaProviderConfiguration userMfaProviderConfiguration);

  /// <summary>
  /// Populate the specified <paramref name="userMfaProviderConfiguration"/> with values from the specified <paramref name="viewModel"/>.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="viewModel"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  public abstract Task<MfaProviderUserSettings> SetUserSettings(Site site, User user, MfaProviderView viewModel, UserMfaProviderConfiguration userMfaProviderConfiguration);

  /// <summary>
  /// Creates a new MFA provider user settings object, populated with default values.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <returns></returns>
  public abstract Task<MfaProviderUserSettings> CreateUserConfiguration(Site site, User user);

  /// <summary>
  /// Displays the user interface for creating a new user configuration for the MFA provider.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="config"></param>
  /// <returns></returns>
  public abstract Task<Nucleus.Abstractions.Authentication.MfaProviderView> BeginAddUserConfiguration(Site site, User user, UserMfaProviderConfiguration config);

  /// <summary>
  /// Displays the setup user interface for re-setting the specified MFA provider configuration.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="config"></param>
  /// <returns></returns>
  public abstract Task<Nucleus.Abstractions.Authentication.MfaProviderView> BeginResetUserConfiguration(Site site, User user, UserMfaProviderConfiguration config);

  /// <summary>
  /// Displays the setup user interface for editing the specified MFA provider configuration.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="config"></param>
  /// <returns></returns>
  public abstract Task<Nucleus.Abstractions.Authentication.MfaProviderView> BeginEditUserConfiguration(Site site, User user, UserMfaProviderConfiguration config);

  /// <summary>
  /// Begins the challenge process for the MFA provider (often by displaying a user interface), 
  /// typically used to verify a user's identity.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="sessionId"></param>
  /// <param name="config"></param>
  /// <param name="returnUrl"></param>  
  /// <returns></returns>
  public abstract Task<MfaProviderView> BeginChallenge(Site site, User user, Guid sessionId, UserMfaProviderConfiguration config, string returnUrl);

  /// <summary>
  /// Executes/sends challenge data for the specified MFA provider's configuration via another channel (not the user interface). For example, send a 
  /// one-time code to the user's email or phone number.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="config"></param>
  /// <returns></returns>
  public abstract Task<Boolean> SendChallengeData(Site site, User user, UserMfaProviderConfiguration config);

  /////// <summary>
  /////// Verifies the challenge response (often a one-time password).
  /////// </summary>
  /////// <param name="site"></param>
  /////// <param name="response"></param>
  /////// <param name="userSettings"></param>
  /////// <returns></returns>
  ////public abstract Task<bool> VerifyResponse(Site site, MfaProviderUserInput response, MfaProviderUserSettings userSettings);

  /// <summary>
  /// Verifies the challenge response entered during login (often one-time password). 
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="response"></param>
  /// <param name="config"></param>
  /// <returns></returns>
  public abstract Task<Boolean> VerifyChallengeResponse(Site site, User user, MfaProviderChallenge response, UserMfaProviderConfiguration config);

  /// <summary>
  /// Verifies the challenge response entered during setup (often one-time password). 
  /// </summary>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <param name="response"></param>
  /// <param name="config"></param>
  /// <returns></returns>
  public abstract Task<MfaProviderView> VerifyConfigurationResponse(Site site, User user, MfaProviderView response, UserMfaProviderConfiguration config);

  
  /////// <summary>
  /////// Generates a challenge response (often a one-time password).
  /////// </summary>
  /////// <param name="site"></param>
  /////// <param name="userSettings"></param>
  /////// <returns></returns>
  ////public abstract Task<String> GetResponse(Site site, MfaProviderUserSettings userSettings);

}