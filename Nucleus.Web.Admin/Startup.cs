using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Nucleus.Abstractions;
using Nucleus.ViewFeatures.ModelBinding;
using Nucleus.Abstractions.Mail;
[assembly: ControlPanelAttribute("Nucleus Control Panel", "/", "~/Admin/Index/Index")]
[assembly: HostingStartup(typeof(Nucleus.Web.Admin.Startup))]

namespace Nucleus.Web.Admin;

public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      services.AddControllers(options =>
      {
        // we must insert our Model Binder Provider first in the list so that it gets called before the default providers
        options.ModelBinderProviders.Insert(0, new InterfaceBinderProvider<IMailSettings>($"{nameof(ViewModels.CommunicationSettings.MailSettings)}.{nameof(ViewModels.CommunicationSettings.MailSettings.SettingsClassType)}"));
        options.ModelBinderProviders.Insert(0, new InterfaceBinderProvider<ISmsSettings>($"{nameof(ViewModels.CommunicationSettings.SmsSettings)}.{nameof(ViewModels.CommunicationSettings.SmsSettings.SettingsClassType)}"));
      });
    });
  }
}