using System;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.IndexNow.Models;

public class Settings
{
  private class SettingsKeys
  {
    public const string MODULESETTING_TITLE = "indexnow:title";
    public const string MODULESETTING_APIKEY = "indexnow:api-key";
    public const string MODULESETTING_USESSL = "indexnow:use-ssl";
  }

  public string ServiceUrl { get; set; } = "https://api.indexnow.org/indexnow";
  public string ApiKey { get; set; }
  public Boolean UseSsl { get; set; } = true;

  public void GetSettings(Site site)
  {
    if (site.SiteSettings.TryGetValue(SettingsKeys.MODULESETTING_TITLE, out string url))
    {
      this.ServiceUrl = url;
    }

    if (site.SiteSettings.TryGetValue(SettingsKeys.MODULESETTING_APIKEY, out string key))
    {
      this.ApiKey = key;
    }

    if (site.SiteSettings.TryGetValue(SettingsKeys.MODULESETTING_USESSL, out Boolean useSsl))
    {
      this.UseSsl = useSsl;
    }
  }

  public void SetSettings(Site site)
  {
    site.SiteSettings.TrySetValue(SettingsKeys.MODULESETTING_TITLE, this.ServiceUrl);
    site.SiteSettings.TrySetValue(SettingsKeys.MODULESETTING_APIKEY, this.ApiKey);
    site.SiteSettings.TrySetValue(SettingsKeys.MODULESETTING_USESSL, this.UseSsl);
  }
}

