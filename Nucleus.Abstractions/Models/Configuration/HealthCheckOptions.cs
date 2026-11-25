using System;
using System.Collections.Generic;

namespace Nucleus.Abstractions.Models.Configuration;

/// <summary>
/// Class used to read health check options from configuration files.
/// </summary>
public class HealthCheckOptions
{
  /// <summary>
  /// Configuration file section path for authentication protocols.
  /// </summary>
  public const string Section = "Nucleus:HealthChecks";

  /// <summary>
  /// Specifies whether health checks are enabled.
  /// </summary>
  public Boolean Enabled { get; set; } = true;

  /// <summary>
  /// Specifies the relative path of the health endpoint. The health endpoint performs a variety of health checks on Nucleus components by calling
  /// all implementations of the <seealso href="https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.diagnostics.healthchecks.ihealthcheck">IHealthCheck</seealso> 
  /// interface. The default value is /_health. 
  /// </summary>   
  public string HealthCheckEndPoint { get; set; } = "/_health";

  /// <summary>
  /// Specifies the relative path of the ready endpoint. The ready endpoint returns a response to indicate whether Nucleus has started.
  /// The default value is /_ready. 
  /// </summary>
  public string ReadyCheckEndPoint { get; set; } = "/_ready";

  /// <summary>
  /// Specifies the relative path of the Live endpoint. The Live endpoint returns a response to indicate that Nucleus can respond to Http requests.
  /// The default value is /_live. 
  /// </summary>
  public string LiveCheckEndPoint { get; set; } = "/_live";

  /// <summary>
  /// A list of roles which can access health checks.  The default value is an empty array, which allows anonymous access.
  /// </summary>
  public IEnumerable<string> RequireRoles { get; set; } = [];

}
