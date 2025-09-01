using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.Email.ViewModels;

public class EmailSettings
{
  public Guid MfaProviderId { get; set; }

  public string Name { get; set; }

  public string ReturnUrl { get; set; }

  public string OneTimePassword { get; set; }
}
