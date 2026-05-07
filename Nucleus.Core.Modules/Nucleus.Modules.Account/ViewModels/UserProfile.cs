using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Nucleus.Modules.Account.ViewModels;

public class UserProfile : IUserProfileViewModel//, IUserMfaProviderViewModel
{
  public string ReturnUrl { get; set; }

  ////public Guid ConfigurationId { get; set;  }

  ////public string ConfigurationName { get; set; }

  ////public string ProviderTypeName { get; set; }

  ////public MfaProviderUserSettings ProviderUserSettings { get; set; }
 
  ////public string ProviderUserSettingsTypeName { get; set; }

  public Nucleus.Abstractions.Models.User User { get; set; }

  public Dictionary<Guid, Nucleus.Abstractions.Models.List> ValuesList { get; set; } = [];

  public List<AvailableMfaProvider> AvailableMfaProviders { get; set; } = [];

  public List<ActiveMfaProvider> ActiveMfaProviders { get; set; } = [];


  //public string MfaProviderTypeName { get; set; }

  //public MfaProviderUserSettings MfaProviderUserSettings { get; set; }
  //public string MfaProviderUserSettingsTypeName { get; set; }

  public class ActiveMfaProvider
  {
    //public Guid Id { get; set; }
    //public string ProviderTypeName { get; set; }
    //public string Name { get; set; }
    //public Dictionary<string, string> Settings { get; set; } = [];
    public ActiveMfaProvider(UserMfaProviderConfiguration config)
    {
      //this.Id = config.Id;
      this.Configuration = config;
      System.ComponentModel.DisplayNameAttribute nameAttribute = Type.GetType(config.ProviderTypeName)
        .GetCustomAttribute<System.ComponentModel.DisplayNameAttribute>();
      this.DisplayName = nameAttribute?.DisplayName ?? config.ProviderTypeName.GetType().Name;
      System.ComponentModel.DescriptionAttribute descriptionAttribute = Type.GetType(config.ProviderTypeName)
        .GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();
      this.ProviderDescription = descriptionAttribute?.Description ?? "";
    }

    public string DisplayName { get; set; }
    public string ProviderDescription { get; set; }    
    public UserMfaProviderConfiguration Configuration { get; set; }
  }

  public class AvailableMfaProvider
  {
    public AvailableMfaProvider(IMfaProvider provider)
    {
      this.ProviderTypeName = provider.GetType().ShortTypeName();

      System.ComponentModel.DisplayNameAttribute nameAttribute = provider
        .GetType()
        .GetCustomAttribute<System.ComponentModel.DisplayNameAttribute>();
      this.DisplayName = nameAttribute?.DisplayName ?? provider.GetType().Name;

      System.ComponentModel.DescriptionAttribute descriptionAttribute = provider
        .GetType()
        .GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();

      this.Description = descriptionAttribute?.Description ?? "";
      

    }

    public string DisplayName { get; set; }

    public string Description { get; set; }

    public string ProviderTypeName { get; set; }
  }
}
