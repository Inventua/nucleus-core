using System;

namespace Nucleus.Abstractions.Models.Cache;

/// <summary>
/// Class used to represent a cache item clear event. 
/// </summary>
public class CacheClearEventArgs : EventArgs
{
  /// <summary>
  /// Name of the cache.
  /// </summary>
  public string CacheName { get; }

  /// <summary>
  /// Constructor used when creating an instance to prepresent an event.
  /// </summary>
  /// <param name="cache"></param>
  public CacheClearEventArgs(ICacheCollection cache) : this(cache.Name)  { }

  /// <summary>
  /// Alkternative constructor.
  /// </summary>
  /// <param name="cacheName"></param>
  public CacheClearEventArgs(string cacheName)
  {
    this.CacheName = cacheName;
  }

  /// <inheritDoc />
  public override string ToString()
  {
    return $"CacheClear: {this.CacheName}";
  }
}
