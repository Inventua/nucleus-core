using Nucleus.Abstractions.Authentication;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;
using Nucleus.Modules.Account.ViewModels;
using System;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.ViewModels;

public class AuthenticatorAppChallenge : Nucleus.Abstractions.Authentication.MfaProviderView
{
  public Guid SessionId { get; set; }

  public string ReturnUrl { get; set; }

  //public string ProviderTypeName { get; set; }

  //public Guid ConfigurationId { get; set; }

  //public string ConfigurationName { get; set; }

  //public MfaProviderUserSettings ProviderUserSettings { get; set; }

  //public string ProviderUserSettingsTypeName { get; set; }

  //public Models.UserInput UserInput { get; set; }
  public string OneTimePassword { get; set; }

  public AuthenticatorAppChallenge()
  {
    this.ProviderTypeName = typeof(AuthenticatorAppMfaProvider).ShortTypeName();
    this.ProviderUserSettingsTypeName = typeof(UserSettings).ShortTypeName();
    this.MfaProviderViewTypeName = this.GetType().ShortTypeName();
  }
}
