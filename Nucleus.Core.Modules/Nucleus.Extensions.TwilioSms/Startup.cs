using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Mail;

[assembly: HostingStartup(typeof(Nucleus.Extensions.TwilioSms.Startup))]

namespace Nucleus.Extensions.TwilioSms;

public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      services.AddTransient<ISmsClient, TwilioSmsClient>();
      services.Configure<TwilioSmsOptions>(context.Configuration.GetSection(TwilioSmsOptions.Section), binderOptions => binderOptions.BindNonPublicProperties = true);
    });
  }
}
