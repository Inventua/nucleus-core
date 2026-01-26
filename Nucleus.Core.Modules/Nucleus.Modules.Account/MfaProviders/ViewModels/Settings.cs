using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Authentication;

namespace Nucleus.Modules.Account.MfaProviders.ViewModels;

public class Settings 
{ 
  public string MfaProviderTypeName { get; set; }

  public MfaProvider MfaProvider { get; set; }

  public Boolean IsVerified { get; set; }

  public Models.MfaProviderSettings ProviderSettings { get; set; }

  public IEnumerable<AvailableMfaProvider> AvailableMfaProviders { get; set; }

  public class AvailableMfaProvider
  {
    public string TypeName { get; set; }
    public string Name { get; set; }
  }

  /// <summary>
  /// Class providing the data for 
  /// </summary>
  public class MfaSettings
  {
    public string Action { get; init; }
    public string Target { get; init; }

    public string HtmlFieldPrefix { get; init; }

    //public string Address { get; set; }

  }
}
