using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
}
