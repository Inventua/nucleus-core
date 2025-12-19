using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Extensions;

namespace Nucleus.Modules.MultiContent.Controllers;

[Extension("MultiContent")]
public class MultiContentSettingsController : Controller
{
  private IWebHostEnvironment WebHostEnvironment { get; }
  private Context Context { get; }
  private IPageModuleManager PageModuleManager { get; }
  private IContentManager ContentManager { get; }
  private FolderOptions FolderOptions { get; }
    

  public MultiContentSettingsController(IWebHostEnvironment webHostEnvironment, IOptions<FolderOptions> folderOptions, Context context, IPageModuleManager pageModuleManager, IContentManager contentManager)
  {
    this.WebHostEnvironment = webHostEnvironment;
    this.Context = context;
    this.FolderOptions = folderOptions.Value;
    this.PageModuleManager = pageModuleManager;
    this.ContentManager = contentManager;
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpGet]
  public async Task<ActionResult> Settings()
  {
    return View("Settings", await BuildSettingsViewModel(null));
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpPost]
  public async Task<ActionResult> Settings(ViewModels.Settings viewModel)
  {
    return View("Settings", await BuildSettingsViewModel(viewModel));
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpPost]
  public async Task<ActionResult> SaveSettings(ViewModels.Settings viewModel)
  { 
    viewModel.SetSettings(this.Context.Module);
   
    await this.PageModuleManager.SaveSettings(this.Context.Page, this.Context.Module);

    return Json(new { Title = "Changes Saved", Message = "Your changes have been saved.", Icon = "alert" });
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpGet]
  [HttpPost]
  public async Task<ActionResult> Create(ViewModels.Settings viewModel)
  {
    return View("Editor", await BuildEditorViewModel(new(), Guid.Empty));
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpGet]
  [HttpPost]
  public async Task<ActionResult> Edit(ViewModels.Editor viewModel, Guid id)
  {
    return View("Editor", await BuildEditorViewModel(viewModel, id));
  }

  [HttpPost]
  public ActionResult ChangeFormat(ViewModels.Editor viewModel, string format)
  {
    viewModel.Content.SanitizeHtml();
    viewModel.Content.ConvertTo(format);
    this.ModelState.Clear();

    return View("Editor", viewModel);
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpPost]
  public async Task<ActionResult> SaveContent(ViewModels.Editor viewModel)
  {
    viewModel.Content.SanitizeHtml();
    await this.ContentManager.Save(this.Context.Module, viewModel.Content);

    return View("_ContentList", await BuildSettingsViewModel(new ViewModels.Settings()));
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpPost]
  public async Task<ActionResult> UpdateTitle(Guid id, string value)
  {
    Content content = await this.ContentManager.Get(id);
    content.Title = value;
    await this.ContentManager.Save(this.Context.Module, content);

    return Ok();
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpPost]
  public async Task<ActionResult> UpdateContent(Guid id, string value)
  {
    // apply inline content edits. The inline editor format is always HTML, so we need to convert the value back to the original content type before saving
    Content content = await this.ContentManager.Get(id);
    string originalContentType = content.ContentType;

    content.Value = value;
    content.ContentType = "text/html";
    content.SanitizeHtml();

    content.ConvertTo(originalContentType);

    await this.ContentManager.Save(this.Context.Module, content);

    return Ok();
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpPost]
  public async Task<ActionResult> Delete(ViewModels.Settings viewModel, Guid id)
  {
    Content content = await this.ContentManager.Get(id);
    await this.ContentManager.Delete(content);

    return View("_ContentList", await BuildSettingsViewModel(viewModel));
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpPost]
  public async Task<ActionResult> MoveUp(ViewModels.Settings viewModel, Guid id)
  {
    await this.ContentManager.MoveUp(this.Context.Module, id);
    return View("_ContentList", await BuildSettingsViewModel(viewModel));
  }

  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  [HttpPost]
  public async Task<ActionResult> MoveDown(ViewModels.Settings viewModel, Guid id)
  {
    await this.ContentManager.MoveDown(this.Context.Module, id);
    return View("_ContentList", await BuildSettingsViewModel(viewModel));
  }

  private async Task<ViewModels.Settings> BuildSettingsViewModel(ViewModels.Settings viewModel)
  {
    if (viewModel == null)
    {
      viewModel = new();
      viewModel.GetSettings(this.Context.Module);
    }

    viewModel.Contents = await this.ContentManager.List(this.Context.Module);

    System.IO.DirectoryInfo thisFolder = new System.IO.DirectoryInfo(this.GetType().Assembly.Location);

    viewModel.Layouts = new();

    // List viewer layouts.  These can be embedded, or shipped in the install set.  The special NucleusModuleEmbedViewerLayouts target in
    // module.build.targets embeds the files (they are also compiled at build time).
    foreach (IFileInfo file in this.WebHostEnvironment.ContentRootFileProvider.GetDirectoryContents("Extensions/MultiContent/Views/ViewerLayouts/")
      .Where(fileInfo => System.IO.Path.GetExtension(fileInfo.Name).Equals(".cshtml", StringComparison.OrdinalIgnoreCase))
      .OrderBy(fileInfo => fileInfo.Name))
    {
      viewModel.Layouts.Add(System.IO.Path.GetFileNameWithoutExtension(file.Name));
    }

    return viewModel;
  }

  private async Task<ViewModels.Editor> BuildEditorViewModel(ViewModels.Editor input, Guid contentId)
  {
    if (input.Content == null)
    {
      if (contentId == Guid.Empty)
      {
        input.Content = new();
      }
      else
      {
        input.Content = await this.ContentManager.Get(contentId);
      }
    }

    return input;
  }

}