using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Modules.Account.ViewModels;

namespace Nucleus.Modules.Account.MfaProviders.Email.ViewModels;

public class EmailSettings //: MultifactorAuthenticationSiteSettings
{
  public Guid MfaConfigurationId { get; set; }

  public string MfaProviderTypeName { get; set; }

  public string Name { get; set; }

  public string EmailAddress { get; set; }

  public Boolean UseAccountEmailAddress { get; set; }

  public Boolean IsVerified { get; set; }

  public string ReturnUrl { get; set; }

  public string OneTimePassword { get; set; }

  public string VerificationStatusMessage { get; set; }
}
