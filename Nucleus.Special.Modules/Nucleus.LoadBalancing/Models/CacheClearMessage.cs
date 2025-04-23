using System;
using System.Text.Json.Serialization;
using Nucleus.Abstractions.Models.Cache;

namespace Nucleus.LoadBalancing.Models;

public class CacheClearMessage : CacheClearEventArgs
{
  public Guid Identity { get; }

  /// <summary>
  /// Constructor used by Json deserialization
  /// </summary>
  /// <param name="cacheName"></param>
  [JsonConstructorAttribute]
  public CacheClearMessage(Guid identity, string cacheName) : base(cacheName)
  {
    this.Identity = identity;
  }
}
