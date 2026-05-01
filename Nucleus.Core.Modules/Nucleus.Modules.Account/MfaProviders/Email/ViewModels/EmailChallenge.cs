using Nucleus.Abstractions.Authentication;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.Email;
using Nucleus.Modules.Account.MfaProviders.Email.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.Email.ViewModels;

public class EmailChallenge : MfaProviderView
{
  public Guid SessionId { get; set; }

  public string OneTimePassword { get; set; }

  public string ReturnUrl { get; set; }

  public EmailChallenge()
  {
    this.ProviderTypeName = typeof(EmailMfaProvider).ShortTypeName();
    this.ProviderUserSettingsTypeName = typeof(UserSettings).ShortTypeName();
    this.MfaProviderViewTypeName = this.GetType().ShortTypeName();
  }
}
