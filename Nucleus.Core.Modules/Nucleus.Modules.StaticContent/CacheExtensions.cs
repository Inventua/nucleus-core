using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Cache;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Modules.StaticContent.Models;
using System;
using System.Threading.Tasks;

namespace Nucleus.Modules.StaticContent;

public static class CacheExtensions
{
  internal static CacheCollection<String, RenderedContent> StaticContentCache(this ICacheManager cacheManager)
  {
    return cacheManager.Get<String, RenderedContent>();
  }

  private static string CreateKey(Site site, File file)
  {
    return site.Id + ":" + file.Id;
  }

  internal static void Remove(this CacheCollection<String, RenderedContent> cacheCollection, Site site, File file)
  {
    cacheCollection.Remove(CreateKey(site, file));
  }

  internal static async Task<RenderedContent> GetAsync(this CacheCollection<String, RenderedContent> cacheCollection, Site site, File file, Func<String, Task<RenderedContent>> itemReader)
  {
    return await cacheCollection.GetAsync(CreateKey(site, file), itemReader);
  }
}
