using System;
using System.Collections.Generic;

namespace Nucleus.Abstractions.Models;

/// <summary>
/// Represents a user's multifactor authentication (MFA) setup.
/// </summary>
public class UserMfaProviderConfiguration : ModelBase
{
  /// <summary>
  /// Unique record identifier.
  /// </summary>
  public Guid Id { get; set; }

  /// <summary>
  /// Provider class type (authenticator app, email).
  /// </summary>
  public string ProviderTypeName { get; set; }

  /// <summary>
  /// Name of the mfa setup.
  /// </summary>
  public string Name { get; set; }

  /// <summary>
  /// Indicates whether the multifactor authentication setup is verified or not.
  /// </summary>
  public Boolean Verified { get; set; } = false;

  /// <summary>
  /// List of settings for the multifactor authentication provider.
  /// </summary>
  public List<UserMfaProviderSetting> Settings { get; set; } = [];
}
