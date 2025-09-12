using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Permissions;
using static Nucleus.Web.Admin.ViewModels.PageEditor;

namespace Nucleus.Web.Admin.ViewModels;

public class PageModuleMove
{
  public PageModule Module { get; set; }

  public Page OriginalPage { get; set; }

  public Page TargetPage { get; set; }

  public PageMenu TargetPageMenu { get; set; }
}
