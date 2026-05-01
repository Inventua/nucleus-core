using Nucleus.Abstractions.Authentication;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.Email.Models;
using System;

namespace Nucleus.Modules.Account.MfaProviders.Email.ViewModels;

public class EmailSettings : MfaProviderView  //: MultifactorAuthenticationSiteSettings
{

  public int VerificationCodeLength { get; set; }

  public string Name { get; set; }

  public string EmailAddress { get; set; }

  public Boolean UseAccountEmailAddress { get; set; }

  public Boolean IsVerified { get; set; }

  public string ReturnUrl { get; set; }

  public string OneTimePassword { get; set; }

  public string VerificationStatusMessage { get; set; }

  public EmailSettings()
  {
    this.ProviderTypeName = typeof(EmailMfaProvider).ShortTypeName();
    this.ProviderUserSettingsTypeName = typeof(UserSettings).ShortTypeName();
    this.MfaProviderViewTypeName = this.GetType().ShortTypeName();
  }
}
