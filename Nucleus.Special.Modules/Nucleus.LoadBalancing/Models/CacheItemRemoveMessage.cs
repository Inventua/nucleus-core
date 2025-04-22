using System;
using System.Text.Json.Serialization;
using Nucleus.Abstractions.Models.Cache;

namespace Nucleus.LoadBalancing.Models;

public class CacheItemRemoveMessage : CacheItemRemoveEventArgs
{
  public Guid Identity { get; }

  /// <summary>
  /// Constructor used by Json deserialization
  /// </summary>
  /// <param name="cacheName"></param>
  /// <param name="key"></param>
  [JsonConstructorAttribute]
  public CacheItemRemoveMessage(Guid identity, string cacheName, string key, string itemType) : base(cacheName, key, itemType)
  {
    this.Identity = identity;
  }
}
