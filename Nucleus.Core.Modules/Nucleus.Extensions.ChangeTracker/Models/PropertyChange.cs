using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Extensions.ChangeTracker.Models;

public class PropertyChange
{
  public string Name { get; set; }

  public string OldValue { get; set; }
  public string NewValue { get; set; }
}
