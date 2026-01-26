////using System.Text;
////using System.Threading.Tasks;
////using Nucleus.Abstractions.Authentication;
////using Nucleus.Abstractions.Models;
////using Nucleus.Extensions;
//////using Nucleus.Modules.Account.MfaProviders.Models;

////namespace Nucleus.Modules.Account.MfaProviders.Models;

////public abstract class MfaProviderConfiguration
////{
////  //public static string GetMfaProviderTypeName(Site site)
////  //{
////  //  if (site.SiteSettings.TryGetValue(MfaProvider.MfaProviderSettingKeys.MFA_SETTING_MFAPROVIDER_TYPENAME, out string providerTypeName))
////  //  {
////  //    return providerTypeName;
////  //  }
////  //  else
////  //  {
////  //    return DEFAULT_MFAPROVIDER;
////  //  }
////  //}

////  public abstract Models.MfaProviderSettings GetSettings(Site site);

////  //public abstract void SetSettings(Site site);

////  public abstract string SiteSettingsView();


////}