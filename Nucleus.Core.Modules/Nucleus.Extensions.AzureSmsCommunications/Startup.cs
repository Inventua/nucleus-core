using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Mail;

[assembly: HostingStartup(typeof(Nucleus.Extensions.AzureSmsCommunications.Startup))]

namespace Nucleus.Extensions.AzureSmsCommunications;

public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      services.AddTransient<ISmsClient, AzureSmsCommunicationsClient>();
      services.Configure<AzureSmsCommunicationsOptions>(context.Configuration.GetSection(AzureSmsCommunicationsOptions.Section), binderOptions => binderOptions.BindNonPublicProperties = true);
    });
  }
}
