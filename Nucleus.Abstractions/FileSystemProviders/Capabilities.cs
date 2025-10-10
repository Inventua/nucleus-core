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
  /// Specifies whether the file system provider supports site home directories. Overide in derived classes to signal that a 
  /// file system provider does not support site home directories.
  /// </summary>
  public bool SupportsSiteHomeDirectory { get; init;  } = true;
}
