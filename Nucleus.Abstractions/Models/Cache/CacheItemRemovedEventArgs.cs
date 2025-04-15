using System;
using System.Text.Json.Serialization;

namespace Nucleus.Abstractions.Models.Cache;

/// <summary>
/// Class used to represent a cache item removed event. This class is used by event handlers, and is also seralized and deserialized to JSON 
/// for transmission to the load blancing cache controller.
/// </summary>
public class CacheItemRemovedEventArgs : EventArgs
{
  /// <summary>
  /// Name of the cache.
  /// </summary>
  public string CacheName { get; }

  /// <summary>
  /// Key of the cache item that was removed, converted to a string using .ToString()
  /// </summary>
  public string Key { get; }

  /// <summary>
  /// Constructor used when creating an instance to prepresent an event.
  /// </summary>
  /// <param name="cache"></param>
  /// <param name="key"></param>
  public CacheItemRemovedEventArgs(ICacheCollection cache, object key)
  {
    this.CacheName = cache.Name;
    this.Key = key.ToString();
  }

  /// <summary>
  /// Constructor used by Json deserialization
  /// </summary>
  /// <param name="cacheName"></param>
  /// <param name="key"></param>
  [JsonConstructorAttribute]
  public CacheItemRemovedEventArgs(string cacheName, string key)
  {
    this.CacheName = cacheName;
    this.Key = key;
  }
}
