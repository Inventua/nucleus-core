using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account;

public static class UserMfaProviderConfigurationExtemsioms
{
  public static string GetDisplayName(this UserMfaProviderConfiguration config)
  {
    try
    {
      return Type.GetType(config.ProviderTypeName).GetFriendlyName();
    }
    catch
    {
      return "";
    }
  }
}
