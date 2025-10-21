using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Abstractions.FileSystemProviders;

/// <summary>
/// File system provider capabilities. 
/// </summary>
public class Capabilities
{
  /// <summary>
  /// Specifies whether the file system provider supports site home directories. A File System Provider can overide 
  /// this value to to signal that a file system provider does not support site home directories.
  /// </summary>
  public bool SupportsSiteHomeDirectory { get; init;  } = true;

  /// <summary>
  /// Specifies the maximum expiry date for a direct Url. The default is 30 days. A File System Provider can overide 
  /// this value to specify that the service requires a shorter maximum expiry date.
  /// </summary>
  public TimeSpan DirectUrlExpiry { get; init; } = TimeSpan.FromDays(30);
}
