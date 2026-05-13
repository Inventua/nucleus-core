using System;

namespace Nucleus.Abstractions.Models.Configuration;

/// <summary>
/// Represents top level Nucleus configuration options.
/// </summary>
public class MachineOptions
{
  /// <summary>
  /// Configuration file section key
  /// </summary>
  public const string Section = "Nucleus";

  /// <summary>
  /// The overidden machine name from Nucleus:MachineName. If not present, defaults to Environment.MachineName
  /// </summary>
  /// <remarks>
  /// In an Azure App service, the machine name changes over time. Users may override the machine name used by instrumentation, logging 
  /// and the task scheduler in appSettings so that a consistent value is used.
  /// </remarks>
  public string MachineName { get; private set; } = Environment.MachineName;

  /// <summary>
  /// Sets the machine name to the specified value.
  /// </summary>
  /// <param name="value">Machine name</param>
  /// <remarks>
  /// This function is intended for use in a workaround to facilitate startup logging, and should not be called by anything 
  /// except LoggingBuilderExtensions.ConfigureTextFileLogger.
  /// </remarks>
  /// <internal>
  /// This function is intended for use in a workaround to facilitate startup logging, and should not be called by anything 
  /// except LoggingBuilderExtensions.ConfigureTextFileLogger.
  /// </internal>
  public void SetMachineName(string value)
  {
    if (!string.IsNullOrEmpty(value))
    {
      this.MachineName = value;
    }
  }

  /// <summary>
  /// Troubleshooting/emergency setting to disable multi-factor authentication. This is intended to be used in an emergency when a system administrator
  /// has lost access to their MFA provider and cannot log in to disable MFA for their account. Setting this value to true will disable MFA for all users.  
  /// </summary>
  public Boolean DisableMultifactorAuthentication { get; set; } = false;
}
