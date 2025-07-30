using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.Authorization;

namespace Nucleus.Modules.MultiContent.Controllers;

[Extension("MultiContent")]
public class MultiContentController : Controller
{
  private Context Context { get; }
  
  private IContentManager ContentManager { get; }
  
  Nucleus.Abstractions.Conversion.ITokenReplacementHandler TokenReplacementHandler { get; }
    

  public MultiContentController(Context context, IContentManager contentManager, Nucleus.Abstractions.Conversion.ITokenReplacementHandler tokenReplacementHandler)
  {
    this.Context = context;
    this.ContentManager = contentManager;
    this.TokenReplacementHandler = tokenReplacementHandler;
  }

  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Viewer", await BuildViewModel());
  }

  private async Task<ViewModels.Viewer> BuildViewModel()
  {
    ViewModels.Viewer viewModel = new();

    viewModel.GetSettings(this.Context.Module);

    viewModel.Layout = $"ViewerLayouts/{viewModel.Layout}.cshtml";

    viewModel.Module = this.Context.Module;

    viewModel.Contents = 
      (await this.ContentManager.List(this.Context.Module))
      .Select(content => new Content() 
      {
        Id = content.Id,
        Title = content.Title,
        Value = viewModel.TokenReplacementEnabled && !User.IsEditing(HttpContext) ? this.TokenReplacementHandler.ReplaceTokens(content.Value) : content.Value,
        ContentType = content.ContentType,
        AddedBy = content.AddedBy,
        ChangedBy = content.ChangedBy,
        DateAdded = content.DateAdded,
        DateChanged = content.DateChanged,
        PageModuleId = content.PageModuleId,
        SortOrder = content.SortOrder
      }).ToList();

    return viewModel;
  }
}