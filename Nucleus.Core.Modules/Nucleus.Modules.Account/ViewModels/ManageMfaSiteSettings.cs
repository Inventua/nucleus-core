using Nucleus.Abstractions.Authentication;
using System;
using System.Collections.Generic;
using static Nucleus.Abstractions.Models.Site;

namespace Nucleus.Modules.Account.ViewModels;

/// <summary>
/// ViewModel for multi-factor authentication settings for a site. This class provides the data for the view that allows 
/// administrators to configure MFA providers for their site. 
/// </summary>
public class ManageMfaSiteSettings
{   
  public MultifactorAuthenticationPolicyOptions SiteMultifactorAuthenticationPolicy { get; set; }
   
  public List<AvailableMfaProvider> AvailableMfaProviders { get; set; }

  public class AvailableMfaProvider
  {
    public string TypeName { get; set; }
    public string Name { get; set; }

    public Boolean Enabled { get; set; }
    public Boolean Enforced { get; set; }
  }
}
