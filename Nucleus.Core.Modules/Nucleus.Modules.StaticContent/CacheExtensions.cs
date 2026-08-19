using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models.Cache;
using Nucleus.Modules.StaticContent.Models;
using System;

namespace Nucleus.Modules.StaticContent;

public static class CacheExtensions
{
  internal static CacheCollection<String, RenderedContent> StaticContentCache(this ICacheManager cacheManager)
  {
    return cacheManager.Get<String, RenderedContent>();
  }
}
