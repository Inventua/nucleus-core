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
using Nucleus.Extensions.ChangeTracker.Models;

namespace Nucleus.Extensions.ChangeTracker.Controllers;
[Extension("ChangeTracker")]
public class ChangeTrackerViewerController : Controller
{
  private Context Context { get; }
  private IPageModuleManager PageModuleManager { get; }
  private ChangeTrackerManager ChangeTrackerManager { get; }

  public ChangeTrackerViewerController(Context Context, IPageModuleManager pageModuleManager, ChangeTrackerManager changeTrackerManager)
  {
    this.Context = Context;
    this.PageModuleManager = pageModuleManager;
    this.ChangeTrackerManager = changeTrackerManager;
  }

  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Viewer", await BuildViewModel());
  }

  private async Task<ViewModels.Viewer> BuildViewModel()
  {
    ViewModels.Viewer viewModel = new();

    //viewModel.GetSettings(this.Context.Module);

    //viewModel.Changes = await this.ChangeTrackerManager.List(this.Context.Site, this.Context.Page);
    viewModel.Changes = await this.ChangeTrackerManager.List(this.Context.Site);
    return viewModel;
  }
}