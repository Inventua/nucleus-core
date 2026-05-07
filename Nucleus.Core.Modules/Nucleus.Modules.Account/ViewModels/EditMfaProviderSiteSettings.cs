using Nucleus.Abstractions.Authentication;
using System;
using System.Collections.Generic;
using static Nucleus.Abstractions.Models.Site;

namespace Nucleus.Modules.Account.ViewModels;

/// <summary>
/// ViewModel for multi-factor authentication settings for a site. This class provides the data for the view that allows 
/// administrators to configure MFA providers for their site. 
/// </summary>
public class EditMfaProviderSiteSettings
{   
  public IMfaProvider MfaProvider { get; set; }
    
  public MfaProviderSiteSettings ProviderSettings { get; set; }

  public string SettingsClassType { get; set; }
}
