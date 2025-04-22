using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;

namespace Nucleus.LoadBalancing.Models;

public class Server
{
  public Guid Id { get; set; }
  public string Name { get; set; }
  public string Description { get; set; }

  public Boolean Enabled{ get; set; }

  public ApiKey ApiKey { get; set; }

}
