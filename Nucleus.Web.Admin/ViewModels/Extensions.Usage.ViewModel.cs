using System.Collections.Generic;
using System;

namespace Nucleus.Web.Admin.ViewModels.Extensions;

public class ExtensionsUsage
{
  public Guid Id { get; set; }
  public Abstractions.Models.Extensions.Package Package { get; set; }
  public Index.ExtensionComponents ExtensionComponents { get; set; } = new();

  public string SiteDefaultLayout { get; set; }
  public string SiteDefaultContainer { get; set; }

}
