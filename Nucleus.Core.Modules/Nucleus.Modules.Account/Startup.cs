using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Authentication;
using Nucleus.Modules.Account.MfaProviders;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp;
using Nucleus.Modules.Account.MfaProviders.Email;
using Nucleus.Modules.Account.MfaProviders.Models;

[assembly: HostingStartup(typeof(Nucleus.Modules.Account.Startup))]

namespace Nucleus.Modules.Account;

public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      services.AddSingleton<MfaProvider, AuthenticatorAppMfaProvider>();
      services.AddSingleton<MfaProvider, EmailMfaProvider>();
    });
  }
}
