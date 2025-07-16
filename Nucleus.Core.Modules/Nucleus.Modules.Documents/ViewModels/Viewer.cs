using System;
using System.Collections.Generic;
using Nucleus.Modules.Documents.Models;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.Documents.ViewModels;

public class Viewer : Models.Settings
{
  public Page Page { get; set; }

  public string SortKey { get; set; }

  public Boolean SortDescending { get; set; }

  public IReadOnlyList<DocumentInfo> Documents { get; set; } = [];
  
  public class DocumentInfo : Document
  {
    public DateTime ModifiedDate { get; set; }
    public long Size { get; set; }
  }
}
