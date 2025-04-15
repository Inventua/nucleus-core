using System;
using System.Text.Json.Serialization;

namespace Nucleus.Abstractions.Models.Cache;

/// <summary>
/// Class used to represent a cache item clear event. This class is used by event handlers, and is also seralized and deserialized to JSON 
/// for transmission to the load blancing cache controller.
/// </summary>
public class CacheClearedEventArgs : EventArgs
{
  /// <summary>
  /// Name of the cache.
  /// </summary>
  public string CacheName { get; }

  /// <summary>
  /// Constructor used when creating an instance to prepresent an event.
  /// </summary>
  /// <param name="cache"></param>
  public CacheClearedEventArgs(ICacheCollection cache)
  {
    this.CacheName = cache.Name;
  }

  /// <summary>
  /// Constructor used by Json deserialization
  /// </summary>
  /// <param name="cacheName"></param>
  [JsonConstructorAttribute]
  public CacheClearedEventArgs(string cacheName)
  {
    this.CacheName = cacheName;
  }
}
