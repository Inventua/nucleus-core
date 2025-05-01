using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Extensions.IndexNow.Models;

internal class IndexNowNotification
{
  [System.Text.Json.Serialization.JsonIgnore]
  public string ServiceUrl { get; init; }

  [System.Text.Json.Serialization.JsonIgnore]
  public Guid PageId { get; init; }

  [System.Text.Json.Serialization.JsonIgnore]
  public int Retries { get; set; } = 0;

  [System.Text.Json.Serialization.JsonPropertyName("host")]
  public string Host { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("key")]
  public string Key { get; init; }

  [System.Text.Json.Serialization.JsonPropertyName("keyLocation")]
  public string KeyLocation { get; init; }


  [System.Text.Json.Serialization.JsonPropertyName("urlList")]
  public List<string> Urls { get; init; } = [];


}
