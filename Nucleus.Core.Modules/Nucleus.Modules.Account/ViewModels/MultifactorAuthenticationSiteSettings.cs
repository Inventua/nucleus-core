using Nucleus.Abstractions.Authentication;
using System;
using System.Collections.Generic;

namespace Nucleus.Modules.Account.ViewModels;

/// <summary>
/// ViewModel for multi-factor authentication settings for a site. This class provides the data for the view that allows 
/// administrators to configure MFA providers for their site. 
/// </summary>
public class MultifactorAuthenticationSiteSettings //: Models.SiteMultifactorAuthenticationSettings
{   
  public IMfaProvider MfaProvider { get; set; }

  //public Boolean IsVerified { get; set; }

  public MfaProviderSiteSettingsBase ProviderSettings { get; set; }
  public string SettingsClassType { get; set; }
    
  public List<AvailableMfaProvider> AvailableMfaProviders { get; set; }

  public class AvailableMfaProvider
  {
    public string TypeName { get; set; }
    public string Name { get; set; }

    public Boolean Enabled { get; set; }
    public Boolean Enforced { get; set; }
  }

  ///// <summary>
  ///// Class providing the data for 
  ///// </summary>
  //public class MfaSettings
  //{
  //  public string Action { get; init; }
  //  public string Target { get; init; }

  //  public string HtmlFieldPrefix { get; init; }

  //  //public string Address { get; set; }

  //}
}
