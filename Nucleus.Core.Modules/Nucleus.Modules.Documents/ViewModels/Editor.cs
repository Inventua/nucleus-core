using Nucleus.Abstractions.Models;
using Nucleus.Modules.Documents.Models;
using System.Collections.Generic;

namespace Nucleus.Modules.Documents.ViewModels;

public class Editor
{
  public string UseLayout { get; set; }

  public Document SelectedDocument { get; set; }

  public List<ListItem> Categories { get; set; }
}
