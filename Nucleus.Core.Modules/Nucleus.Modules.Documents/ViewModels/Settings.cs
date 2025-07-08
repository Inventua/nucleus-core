using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Modules.Documents.Models;
using System.Collections.Generic;

namespace Nucleus.Modules.Documents.ViewModels;

public class Settings : Models.Settings
{
  public List<Document> Documents { get; set; }

  public List CategoryList { get; set; }

  public IEnumerable<List> Lists { get; set; }

  public List<string> Layouts { get; set; }

  public List<SelectListItem> SortOrders { get; set; }

  public Folder SelectedFolder { get; set; }
}
