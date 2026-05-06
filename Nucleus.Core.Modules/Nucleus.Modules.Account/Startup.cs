using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Authentication;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp;
using Nucleus.Modules.Account.MfaProviders.Email;
using Nucleus.ViewFeatures.ModelBinding;

[assembly: HostingStartup(typeof(Nucleus.Modules.Account.Startup))]

namespace Nucleus.Modules.Account;

public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      services.AddSingleton<IMfaProvider, AuthenticatorAppMfaProvider>();
      services.AddSingleton<IMfaProvider, EmailMfaProvider>();

      services.AddControllers(options =>
      {
        // we must insert our Model Binder Provider first in the list so that it gets called before the default providers
        options.ModelBinderProviders.Insert(0, new InterfaceBinderProvider<MfaProviderSiteSettings>($"{nameof(ViewModels.MultifactorAuthenticationSiteSettings.SettingsClassType)}"));
        options.ModelBinderProviders.Insert(0, new InterfaceBinderProvider<MfaProviderUserSettings>($"{nameof(MfaProviderView.ProviderUserSettingsTypeName)}"));
        options.ModelBinderProviders.Insert(0, new InterfaceBinderProvider<MfaProviderView>($"{nameof(MfaProviderView.MfaProviderViewTypeName)}"));
        options.ModelBinderProviders.Insert(0, new InterfaceBinderProvider<MfaProviderChallenge>($"{nameof(MfaProviderView.MfaProviderViewTypeName)}"));
      });
    });
  }
}
