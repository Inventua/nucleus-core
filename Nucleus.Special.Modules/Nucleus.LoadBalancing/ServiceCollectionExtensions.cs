using System;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Nucleus.LoadBalancing;

/// <summary>
/// Extension methods for configuring load balancing services.
/// </summary>
internal static class ServiceCollectionExtensions
{
  public static IServiceCollection AddLoadBalancingDataProtection(this IServiceCollection services)
  {
    services.AddSingleton<DataKeysRepository>();

    services.AddDataProtection()
      .SetApplicationName("Nucleus");

    // We use a PostConfigure class to configure our key management implementation so that we override any other system components which try to 
    // configure data protection using the conventional services.AddDataProtection().PersistKeysToX methods.
    services.ConfigureOptions<ConfigureKeyManagement>();

    return services;
  }

  /// <summary>
  /// Class to Post-configure KeyManagementOptions. We must use a PostConfigure class in order to ensure that any other parts of the system
  /// which try to set .PersistKeysToX (like the Nucleus core .Startup code, which defaults to .PersistKeysToFileSystem in Linux) are overridden 
  /// by our DataKeysRepository implementation.
  /// </summary>
  internal class ConfigureKeyManagement : IPostConfigureOptions<KeyManagementOptions>
  {
    private IServiceProvider Services { get; }

    public ConfigureKeyManagement(IServiceProvider services)
    {
      this.Services = services;
    }

    public void PostConfigure(string name, KeyManagementOptions options)
    {
      options.XmlRepository = this.Services.GetService<DataKeysRepository>();
    }
  }
}
