using System.Collections.Generic;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.DataViewer.DataSources.WebApi;

public class WebApiDataSourceSettings : IDataSourceSettings
{
  private static class SettingKeys
  {
    public const string WEBAPI_ENDPOINT = "webapi:endpoint";
    public const string WEBAPI_METHOD = "webapi:method";
    public const string WEBAPI_PATH = "webapi:path";
    public const string WEBAPI_AUTHENTICATION = "webapi:authentication";
  }

  public string Endpoint { get; set; }
  public string Method { get; set; } = "GET";
  public string Path { get; set; } = "$.*";
  public List<Models.Header> Headers { get; set; } = [];

  public readonly string[] Methods = [ "GET" ];

  public void GetSettings(PageModule module)
  {
    this.Endpoint = module.ModuleSettings.Get(SettingKeys.WEBAPI_ENDPOINT, this.Endpoint);
    this.Method = module.ModuleSettings.Get(SettingKeys.WEBAPI_METHOD, this.Method);
    this.Path = module.ModuleSettings.Get(SettingKeys.WEBAPI_PATH, this.Path);
  }

  public void UseSettings(WebApiDataSourceSettings settings)
  {
    this.Endpoint = settings.Endpoint;
    this.Method = settings.Method;
    this.Path = settings.Path;
  }

  public void SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(SettingKeys.WEBAPI_ENDPOINT, this.Endpoint);
    module.ModuleSettings.Set(SettingKeys.WEBAPI_METHOD, this.Method);
    module.ModuleSettings.Set(SettingKeys.WEBAPI_PATH, this.Path);
  }
}
