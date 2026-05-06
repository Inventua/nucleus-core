using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;
using System;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.ViewModels;

public class AuthenticatorAppUserSettings : Nucleus.Abstractions.Authentication.MfaProviderView 
{  
  public int VerificationCodeLength { get; set; }    

  public string ReturnUrl { get; set; }

  public string QrCodeAsSvg { get; set; }

  public string SecretKey { get; set; }


  public AuthenticatorAppUserSettings()
  {
    this.ProviderTypeName = typeof(AuthenticatorAppMfaProvider).ShortTypeName();
    this.ProviderUserSettingsTypeName = typeof(UserSettings).ShortTypeName();
    this.MfaProviderViewTypeName = this.GetType().ShortTypeName();
  }
}
