using Nucleus.Abstractions.Models;
using System;
using System.Collections.Generic;

namespace Nucleus.Abstractions.Authentication;

/// <summary>
/// Class used to pass the information needed to display a challenge user interface for a user 
/// for multi-factor authentication (MFA), using a specific provider. 
/// </summary>
public abstract class MfaProviderChallenge : MfaProviderView
{
  /// <summary>
  /// Gets or sets the URL that the user is redirected to after login or cancel.
  /// </summary>
  public string ReturnUrl { get; set; }

  /// <summary>
  /// The unique identifier for the MFA session. This is used to identify the user when checking 
  /// that the MFA response is valid.
  /// </summary>
  public Guid SessionId { get; set; }

  /// <summary>
  /// A collection of alternative multi-factor authentication (MFA) providers configured for the user.
  /// </summary>
  /// <remarks>
  /// This property is used to display a list of alternative MFA providers.This can be useful for 
  /// providing backup authentication options or supporting different authentication scenarios.
  /// </remarks>
  public List<UserMfaProviderConfiguration> AlternativeUserMfaProviders { get; set; } = [];
}
