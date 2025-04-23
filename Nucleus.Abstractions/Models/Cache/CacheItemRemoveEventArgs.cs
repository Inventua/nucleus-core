using System;

namespace Nucleus.Abstractions.Models.Cache;

/// <summary>
/// Class used to represent a cache item removed event. This class is used by event handlers, and is also seralized and deserialized to JSON 
/// for transmission to the load blancing cache controller.
/// </summary>
public class CacheItemRemoveEventArgs : EventArgs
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
  /// Item type (class name) of the cache item that was removed, used for logging and troubleshooting.
  /// </summary>
  public string ItemType { get; }

  /// <summary>
  /// Constructor used when creating an instance to prepresent an event.
  /// </summary>
  /// <param name="cache"></param>
  /// <param name="key"></param>
  /// <param name="itemType"></param>
  public CacheItemRemoveEventArgs(ICacheCollection cache, object key, string itemType) : this (cache.Name, key.ToString(), itemType) { }

  /// <summary>
  /// Alternative constructor.
  /// </summary>
  /// <param name="cacheName"></param>
  /// <param name="key"></param>
  /// <param name="itemType"></param>
  public CacheItemRemoveEventArgs(string cacheName, string key, string itemType)
  {
    this.CacheName = cacheName;
    this.Key = key;
    this.ItemType = itemType;
  }

  /// <inheritDoc />
  public override string ToString()
  {
    return $"CacheItemRemove: {this.CacheName},{this.Key}";
  }
}
