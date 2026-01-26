using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.ViewModels;

public class AuthenticatorAppUserSettings : MfaProviders.ViewModels.Settings
{
  public Guid MfaConfigurationId { get; set; }

  public string Name { get; set; } 

  public string ReturnUrl { get; set; }

  public string QrCodeAsSvg { get; set; }

  public string OneTimePassword { get; set; }

  public string VerificationStatusMessage { get; set; }

}
