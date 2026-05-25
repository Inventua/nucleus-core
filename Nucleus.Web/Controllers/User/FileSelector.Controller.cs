using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;

#nullable enable

namespace Nucleus.Web.Controllers;

/// <summary>
/// Provides file selector/upload functionality for Html editor plugins.
/// </summary>
[Area(AREA_NAME)]
public class FileSelectorController : Controller
{
  public const string AREA_NAME = "User";
  private Context Context { get; }
  private IFileSystemManager FileSystemManager { get; }

  public FileSelectorController(Context context, IFileSystemManager fileSystemManager)
  {
    this.Context = context;
    this.FileSystemManager = fileSystemManager;
  }

  [HttpGet]
  [IgnoreAntiforgeryToken]
  public async Task <ActionResult> Index(string? encodedFileId, string pattern, Boolean showUpload = false, string uploadFilter = "", Boolean showImagePreview = true, Boolean showSelectAnother = true, string noFilesMessage = "(no files)")
  {
    ViewModels.User.FileSelector viewModel = new();
    
    if (!String.IsNullOrEmpty(encodedFileId))
    {
      Guid fileId = Guid.Parse(System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(encodedFileId)));
      viewModel.File = await this.FileSystemManager.GetFile(this.Context.Site, fileId);
    }

    viewModel.Pattern = pattern;
    viewModel.ShowSelectAnother = showSelectAnother;
    viewModel.NoFilesMessage = noFilesMessage;
    viewModel.ShowImagePreview = showImagePreview;
    viewModel.ShowUpload = showUpload;
    viewModel.UploadFilter = uploadFilter;

    return View("Index", viewModel);
  }

  [HttpPost]
  [IgnoreAntiforgeryToken]
  public ActionResult Index(ViewModels.User.FileSelector viewModel, string pattern, Boolean showUpload = false, string uploadFilter = "", Boolean showImagePreview = true, Boolean showSelectAnother = true, string noFilesMessage = "(no files)")
  {
    viewModel.Pattern = pattern;
    viewModel.ShowSelectAnother = showSelectAnother;
    viewModel.NoFilesMessage = noFilesMessage;
    viewModel.ShowImagePreview = showImagePreview;
    viewModel.ShowUpload = showUpload;
    viewModel.UploadFilter = uploadFilter;

    return View("Index", viewModel);
  }

  [HttpPost]
  [IgnoreAntiforgeryToken]
  public ActionResult SelectAnother(ViewModels.User.FileSelector viewModel)
  {
    viewModel.File.ClearSelection();

    return View("Index", viewModel);
  }

  [HttpPost]
  [IgnoreAntiforgeryToken]
  public async Task<ActionResult> UploadFile(ViewModels.User.FileSelector viewModel, [FromForm] IFormFile mediaFile)
  {
    if (mediaFile != null)
    {
      viewModel.File.Parent = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.File.Parent.Id);
      using (System.IO.Stream fileStream = mediaFile.OpenReadStream())
      {
        viewModel.File = await this.FileSystemManager.SaveFile(this.Context.Site, viewModel.File.Provider, viewModel.File.Parent.Path, mediaFile.FileName, fileStream, false);
      }
    }
    else
    {
      return BadRequest();
    }

    return View("Index", viewModel);
  }
}

