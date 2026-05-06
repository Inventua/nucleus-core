using Nucleus.Abstractions.Authentication;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;
using Nucleus.Modules.Account.ViewModels;
using System;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.ViewModels;

public class AuthenticatorAppChallenge : Nucleus.Abstractions.Authentication.MfaProviderChallenge
{
  public int VerificationCodeLength { get; set; }

  public AuthenticatorAppChallenge()
  {
    this.ProviderTypeName = typeof(AuthenticatorAppMfaProvider).ShortTypeName();
    this.ProviderUserSettingsTypeName = typeof(UserSettings).ShortTypeName();
    this.MfaProviderViewTypeName = this.GetType().ShortTypeName();
  }
}
