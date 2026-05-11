using Nucleus.Abstractions.Models;
using System;
using System.Collections.Generic;

namespace Nucleus.Modules.Account.ViewModels;

public class UserProfile : IUserProfileViewModel
{
  public string ReturnUrl { get; set; }

  public Nucleus.Abstractions.Models.User User { get; set; }
  public string SelectTabIndex { get; set; }  

  public Boolean IsMfaConfigurationRequired { get; set; }

  public Dictionary<Guid, Nucleus.Abstractions.Models.List> ValuesList { get; set; } = [];

  public List<AvailableMfaProvider> AvailableMfaProviders { get; set; } = [];

  public List<ActiveMfaProvider> ActiveMfaProviders { get; set; } = [];

  public class ActiveMfaProvider
  {
    public string DisplayName { get; set; }

    public string ProviderDescription { get; set; }    

    public UserMfaProviderConfiguration Configuration { get; set; }
  }

  public class AvailableMfaProvider
  {
    public string DisplayName { get; set; }

    public string Description { get; set; }

    public string ProviderTypeName { get; set; }


    public Boolean Enabled { get; set; }
    public Boolean Enforced { get; set; }
  }
}
