using System.Collections.Generic;
using Nucleus.Abstractions.Models;
using Nucleus.LoadBalancing.Models;

namespace Nucleus.LoadBalancing.ViewModels;

public class Settings 
{
  public List<Server> Servers { get; set; }
  public IEnumerable<ApiKey> ApiKeys { get; set; }

}
