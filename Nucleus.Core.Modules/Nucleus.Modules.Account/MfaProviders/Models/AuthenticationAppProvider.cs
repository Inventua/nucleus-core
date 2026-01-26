//using System;
//using System.ComponentModel;
//using Nucleus.Abstractions.Models;

//namespace Nucleus.Modules.Account.MfaProviders.Models;

//[DisplayName("Authentication App")]
//internal class AuthenticationAppProvider : MfaProvider
//{
//  public override AuthenticatorAppSettings GetSettings(Site site)
//  {
//    AuthenticatorAppSettings settings = new();
//    settings.GetSettings(site);

//    return settings;
//  }

//  public override void SetSettings(Site site)
//  {
//    throw new NotImplementedException();
//  }

//  public override string SiteSettingsView() => $"~/Extensions/Account/Views/MfaProvider/_AuthenticationAppSettings.cshtml";

//}
