using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Extensions.Authorization;
using Nucleus.ViewFeatures;

namespace Nucleus.Web.Controllers.Admin;

[Area("Admin")]
public class IndexController : Controller
{
  ILogger<IndexController> Logger { get; }

  /// <summary>
  /// Current Nucleus context.
  /// </summary>
  /// <remarks>
  /// For requests to the admin components, the context will only ever contain a Site, the Page and Module properties 
  /// will be null.
  /// </remarks>
  private Context Context { get; set; }
  private IPageManager PageManager { get; }
  private IOptions<StoreOptions> StoreOptions { get; }

  public IndexController(Context context, IPageManager pageManager, IOptions<StoreOptions> storeOptions, ILogger<IndexController> logger)
  {
    this.Context = context;
    this.PageManager = pageManager;
    this.StoreOptions = storeOptions;

    this.Logger = logger;
  }

  /// <summary>
  /// Display the admin controls "minimized" menu
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Index(Guid pageId)
  {
    // For requests to the admin components, the context will only ever contain a Site, the Page and Module properties will be null.
    // We pass the page Id in to the admin request as a query string element.
    Page page = await this.PageManager.Get(pageId);

    ViewModels.Admin.Index viewModel = new()
    {
      CurrentPage = this.Context.Page,
      IsSystemAdministrator = ControllerContext.HttpContext.User.IsSystemAdministrator(),
      IsSiteAdmin = ControllerContext.HttpContext.User.IsSiteAdmin(Context.Site),

      CanEditPage = ControllerContext.HttpContext.User.HasEditPermission(this.Context.Site, page),
      CanEditContent = ControllerContext.HttpContext.User.CanEditContent(this.Context.Site, page),

      StoreUrls = this.StoreOptions.Value
        .Stores
        .Select(store => new System.Uri(new System.Uri(store.BaseUrl), store.ViewerPath).ToString())
    };

    viewModel.IsEditMode = (viewModel.CanEditContent && ControllerContext.HttpContext.User.IsEditing(ControllerContext.HttpContext));
    viewModel.ControlPanelDockingCssClass = viewModel.CanEditContent && ControllerContext.HttpContext.IsTopDockSelected() ? "control-panel-dock-top" : "";
   
    return View("Index", viewModel);
  }
    
}