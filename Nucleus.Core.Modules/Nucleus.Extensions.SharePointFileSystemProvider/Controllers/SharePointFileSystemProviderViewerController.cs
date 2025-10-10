using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Extensions;
using Nucleus.Extensions.SharePointFileSystemProvider.Models;

namespace Nucleus.Extensions.SharePointFileSystemProvider.Controllers;
[Extension("SharePointFileSystemProvider")]
public class SharePointFileSystemProviderViewerController : Controller
{
  private Context Context { get; }
  private IPageModuleManager PageModuleManager { get; }

  public SharePointFileSystemProviderViewerController(Context Context, IPageModuleManager pageModuleManager)
  {
    this.Context = Context;
    this.PageModuleManager = pageModuleManager;
  }

  [HttpGet]
  public ActionResult Index()
  {
    return View("Viewer", BuildViewModel());
  }

  private ViewModels.Viewer BuildViewModel()
  {
    ViewModels.Viewer viewModel = new();

    viewModel.GetSettings(this.Context.Module);
    return viewModel;
  }
}