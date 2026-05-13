using Nucleus.Abstractions.Authentication;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.Email.Models;

namespace Nucleus.Modules.Account.MfaProviders.Email.ViewModels;

public class EmailChallenge : MfaProviderChallenge
{
 
  public int VerificationCodeLength { get; set; }

  public string VerificationStatusMessage { get; set; }

  public string ObfuscatedEmail { get; set; }
 
  public EmailChallenge()
  {
    this.ProviderTypeName = typeof(EmailMfaProvider).ShortTypeName();
    this.ProviderUserSettingsTypeName = typeof(UserSettings).ShortTypeName();
    this.MfaProviderViewTypeName = this.GetType().ShortTypeName();
  }
}
