using Nucleus.Abstractions.Authentication;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;
using Nucleus.Modules.Account.ViewModels;
using System;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.ViewModels;

public class AuthenticatorAppUserSettings : Nucleus.Abstractions.Authentication.MfaProviderView //: MultifactorAuthenticationSiteSettings
{
  //public Guid ConfigurationId { get; set; }

  //public string ConfigurationName { get; set; }

  //public string ProviderTypeName { get; set; }

  //public MfaProviderUserSettings ProviderUserSettings { get; set; }

  //public string ProviderUserSettingsTypeName { get; set; }

  public int VerificationCodeLength { get; set; }
  
  

  public string ReturnUrl { get; set; }

  public string QrCodeAsSvg { get; set; }

  public string SecretKey { get; set; }

  public string OneTimePassword { get; set; }

  public string VerificationStatusMessage { get; set; }

  public Boolean IsVerified { get; set; }

  public AuthenticatorAppUserSettings()
  {
    this.ProviderTypeName = typeof(AuthenticatorAppMfaProvider).ShortTypeName();
    this.ProviderUserSettingsTypeName = typeof(UserSettings).ShortTypeName();
    this.MfaProviderViewTypeName = this.GetType().ShortTypeName();
  }
}
