using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Nucleus.Extensions;

/// <summary>
/// Extensions for the User class.
/// </summary>
public static class UserExtensions
{
  /// <summary>
  /// Retrieve a true/false value indicating whether the user is a system administrator.
  /// </summary>
  /// <param name="user"></param>
  /// <returns></returns>
  public static Boolean IsSystemAdministrator(this User user)
  {
    if (user.Approved && user.Verified)
    {
      return user.IsSystemAdministrator;
    }
    else
    {
      // If the user account isn't approved and verified, the user doesn't have system admin rights.  System admins can be 
      // "un-approved" and/or "un-verified"
      return false;
    }
  }

  /// <summary>
  /// Retrieve a true/false value indicating whether the user s a site administrator or system administrator.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <returns></returns>
  public static Boolean IsSiteAdmin(this User user, Site site)
  {
    if (user.Approved && user.Verified)
    {
      return user.IsSystemAdministrator() || (site.AdministratorsRole != null && user.Roles.Where(role => role.Id == site.AdministratorsRole.Id).Any());
    }
    else
    {
      // If the user account isn't approved and verified, the user doesn't have site admin rights
      return false;
    }
  }

  /// <summary>
  /// Return a copy of the supplied user with sensitive data (role memberships, and most secrets) removed.
  /// </summary>
  /// <param name="user"></param>
  /// <returns></returns>
  public static User GetCensored(this User user)
  {
    return new User()
    {
      Id = user.Id,
      Profile = user.Profile,
      UserName = user.UserName,
      Secrets = new()
      {
        PasswordResetToken = user.Secrets?.PasswordResetToken,
        PasswordResetTokenExpiryDate = user.Secrets?.PasswordResetTokenExpiryDate,
        VerificationToken = user.Secrets?.VerificationToken,
        VerificationTokenExpiryDate = user.Secrets?.VerificationTokenExpiryDate
      },
      Approved = user.Approved,
      Verified = user.Verified
    };
  }

  /// <summary>
  /// Return whether the specified user needs to configure multi-factor authentication.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="availableMfaProviders"></param>
  /// <returns></returns>
  public static Boolean IsMfaConfigurationRequired(this User user, Site site, IEnumerable<IMfaProvider> availableMfaProviders)
  {
    if (site.MultifactorAuthenticationPolicy != Site.MultifactorAuthenticationPolicyOptions.Disabled && !user.IsSystemAdministrator)
    {
      foreach (IMfaProvider availableProvider in availableMfaProviders)
      {
        MfaProviderSiteSettings settings = availableProvider?.GetSiteSettings(site).Result;

        if (settings?.Enabled == true)
        {
          if (settings?.Enforced == true)
          {
            // the provider is set to "enforced" so the user must configure this provider
            if (!user.MfaProviderConfigurations.Any(config => config.ProviderTypeName.Equals(availableProvider.GetType().ShortTypeName(), StringComparison.OrdinalIgnoreCase) && config.Verified))
            {
              // no configuration for this provider and the current user, so MFA setup is required
              return true;
            }
          }
          else if (site.MultifactorAuthenticationPolicy == Site.MultifactorAuthenticationPolicyOptions.Required)
          {
            // the provider is optional, but the user has no other verified MFA provider configurations, so MFA setup is required
            if (!user.MfaProviderConfigurations.Any(config => config.Verified))
            {
              return true;
            }
          }
        }
      }
    }

    return false;
  }
}
