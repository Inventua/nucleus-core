using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models.Configuration;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Managers;
using Nucleus.ViewFeatures;
using Nucleus.Extensions.Authorization;
using Nucleus.Extensions;
using Microsoft.AspNetCore.Authorization;

namespace Nucleus.Web.Controllers
{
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
    [HttpPost]
    public ActionResult Index(ViewModels.User.FileSelector viewModel, string pattern, Boolean showUpload = false, string uploadFilter = "", Boolean showImagePreview = true, Boolean showSelectAnother = true, string noFilesMessage= "(no files)")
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
    public ActionResult SelectAnother(ViewModels.User.FileSelector viewModel)
    {
      viewModel.File.ClearSelection();

      return View("Index", viewModel);
    }

    [HttpPost]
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
}

