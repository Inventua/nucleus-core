////using System;
////using System.Collections.Generic;
////using System.Linq;
////using Microsoft.AspNetCore.Hosting;
////using Newtonsoft.Json.Linq;
////using Nucleus.Extensions;

////namespace Nucleus.LoadBalancing.Models;

////public class Settings
////{
////  public const string Section = "Nucleus:LoadBalancing";

////  private class SettingsKeys
////  {
////    public const string MODULESETTING_SERVERS_PREFIX = "loadbalancing:servers";
////  }
  
////  public Boolean Enabled { get; set;  }

////  public List<string> Servers { get; set; } = [];

////  public void GetSettings(IWebHostEnvironment hostingEnvironment)
////  {
////    JObject appSettings = LoadConfiguration(hostingEnvironment);

////    if (appSettings != null)
////    {
////      JObject nucleusSection = appSettings["Nucleus"] as JObject;

////      if (nucleusSection != null)
////      {
////        JObject loadBalancingSection = nucleusSection["LoadBalancing"] as JObject;

////        if (loadBalancingSection != null)
////        {
////          this.Enabled = loadBalancingSection[nameof(Enabled)]?.Value<Boolean>() ?? false;
////          this.Servers = loadBalancingSection[nameof(Servers)].Select(item => item.Value<string>()).ToList();                    
////        }
////      }
////    }
////  }

////  public void SetSettings(IWebHostEnvironment hostingEnvironment)
////  {
////    List<string> servers = this.Servers.Where(server => !String.IsNullOrEmpty(server)).ToList();

////    JObject appSettings = LoadConfiguration(hostingEnvironment);

////    if (appSettings != null)
////    {
////      JObject nucleusSection = appSettings["Nucleus"] as JObject;

////      if (nucleusSection == null)
////      {
////        nucleusSection.Add("Nucleus", JToken.FromObject(new object()));
////        nucleusSection = appSettings["Nucleus"] as JObject;
////      }
        
////      if (nucleusSection != null)
////      {
////        JObject loadBalancingSection = nucleusSection["LoadBalancing"] as JObject;

////        if (loadBalancingSection == null)
////        {
////          nucleusSection.Add("LoadBalancing", JToken.FromObject(new object()));
////          loadBalancingSection = nucleusSection["LoadBalancing"] as JObject;
////        }

////        loadBalancingSection[nameof(Enabled)] = this.Enabled;

////        JArray serversSection = loadBalancingSection[nameof(Servers)] as JArray;

////        if (serversSection == null)
////        {
////          loadBalancingSection.Add(nameof(Servers), JToken.FromObject(servers));
////          //serversSection = loadBalancingSection["Servers"] as JArray;
////        }
////        else
////        {
////          serversSection.ReplaceAll(servers);
////        }

////        System.IO.File.WriteAllText(BuildConfigurationSettingsFilename(hostingEnvironment), appSettings.ToString());
////      }
////    }
////    else
////    {
////      throw new InvalidOperationException();
////    }

////  }

////  private static string BuildConfigurationSettingsFilename(IWebHostEnvironment hostingEnvironment)
////  {
////    return $"appSettings.{hostingEnvironment.EnvironmentName}.json";
////  }

////  private static JObject LoadConfiguration(IWebHostEnvironment hostingEnvironment)
////  {
////    string appSettingsFileName = BuildConfigurationSettingsFilename(hostingEnvironment);

////    if (System.IO.File.Exists(appSettingsFileName))
////    {
////      JsonLoadSettings settings = new()
////      {
////        CommentHandling = CommentHandling.Load, 
////        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Replace,
////      };

////      return JObject.Parse(System.IO.File.ReadAllText(appSettingsFileName), settings) as JObject;
////    }

////    return null;
////  }
////}

