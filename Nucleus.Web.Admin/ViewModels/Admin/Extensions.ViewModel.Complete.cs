using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Web.ViewModels.Admin.Extensions;

public class Complete
{

  public string Title { get; set; } = "Installation Complete.";

  public List<string> Messages { get; init; } = [];

}
