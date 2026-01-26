////using System;
//////using System.Collections.Generic;
//////using System.Linq;
//////using System.Text;
//////using System.Threading.Tasks;
////using System.ComponentModel;
////using Nucleus.Abstractions.Models;
////using Nucleus.Modules.Account.MfaProviders.Models;

////namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;
////internal class AuthenticationAppConfiguration : MfaProviderConfiguration
////{
////  public override MfaProviderConfiguration GetSettings(Site site)
////  {
////    AuthenticationAppSettings settings = new();
////    settings.GetSettings(site);

////    return settings;
////  }

////  //public override void SetSettings(Site site)
////  //{
////  //  throw new NotImplementedException();
////  //}

////  public override string SiteSettingsView() => $"~/Extensions/Account/Views/MfaProvider/_AuthenticationAppConfiguration.cshtml";
////}
