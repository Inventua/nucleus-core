using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Conversion;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;

namespace Nucleus.Modules.TextHtml.Controllers;

[Extension("TextHtml")]
public class TextHtmlController : Controller
{
  private Context Context { get; }
  private IPageModuleManager PageModuleManager { get; }
  private IContentManager ContentManager { get; }
  
  public TextHtmlController(Context Context, IPageModuleManager pageModuleManager, IContentManager contentManager)
  {
    this.Context = Context;
    this.PageModuleManager = pageModuleManager;
    this.ContentManager = contentManager;
  }

  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Viewer", await BuildViewModel());
  }

  private async Task<ViewModels.Viewer> BuildViewModel()
  {
    ViewModels.Viewer viewModel = new ViewModels.Viewer();

    if (this.Context.Module != null)
    {
      viewModel.GetSettings(this.Context.Module);
      viewModel.Content = (await this.ContentManager.List(this.Context.Module)).FirstOrDefault();
    }

    // disable token replacement if the user is in edit mode
    if (User.IsEditing(HttpContext))
    {
      viewModel.TokenReplacementEnabled = false;
    }

    return viewModel;
  }
}
