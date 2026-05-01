using System;
using Nucleus.Abstractions.Models;

namespace Nucleus.Abstractions.Authentication;

/// <summary>
/// Base class provider settings for user settings ( move to abstract?) 
/// </summary>
public abstract class MfaProviderUserSettings
{
  ///// <summary>
  ///// Id of the MFA provider configuration (the database entries).
  ///// </summary>
  //public Guid MfaConfigurationId { get; private set;  }

  /// <summary>
  /// Populate the provider settings from the user MFA provider configuration.  
  /// </summary>
  /// <param name="userMfaProviderConfiguration"></param>
  public abstract void GetSettings(UserMfaProviderConfiguration userMfaProviderConfiguration);
  //{
  //  this.MfaConfigurationId = userMfaProviderConfiguration.Id;
  //}

  /// <summary>
  /// Sets the configuration settings for the user's multi-factor authentication (MFA) provider.
  /// </summary>
  /// <param name="userMfaProviderConfiguration">The configuration to apply to the user's MFA provider. Cannot be null.</param>
  public abstract void SetSettings(UserMfaProviderConfiguration userMfaProviderConfiguration);
}
