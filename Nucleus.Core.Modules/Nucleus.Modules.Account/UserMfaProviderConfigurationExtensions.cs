using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using System;

namespace Nucleus.Modules.Account;

public static class UserMfaProviderConfigurationExtensions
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
