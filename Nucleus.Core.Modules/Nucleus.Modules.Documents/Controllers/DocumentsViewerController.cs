using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.Documents.Controllers;

[Extension("Documents")]
public class DocumentsViewerController : Controller
{
  private const string DOCUMENT_VIEWER_PATH = "Extensions/Documents/Views/";

  private IWebHostEnvironment WebHostEnvironment { get; }
  private Context Context { get; }
  private IFileSystemManager FileSystemManager { get; }
  private DocumentsManager DocumentsManager { get; }

  public DocumentsViewerController(IWebHostEnvironment webHostEnvironment, Context context, IFileSystemManager fileSystemManager, DocumentsManager documentsManager)
  {
    this.WebHostEnvironment = webHostEnvironment;
    this.Context = context;
    this.FileSystemManager = fileSystemManager;
    this.DocumentsManager = documentsManager;
  }

  [HttpGet]
  public async Task<ActionResult> Index(string sortkey, Boolean? descending)
  {
    return View("Viewer", await BuildViewModel(sortkey, descending != false));
  }

  private async Task<ViewModels.Viewer> BuildViewModel(string sortkey, Boolean descending)
  {
    ViewModels.Viewer viewModel = new();

    viewModel.GetSettings(this.Context.Module);

    viewModel.SortKey = !String.IsNullOrEmpty(sortkey) ? sortkey : viewModel.DefaultSortOrder;
    viewModel.SortDescending = descending;
    viewModel.Page = this.Context.Page;

    string layoutPath = $"ViewerLayouts/{viewModel.Layout}.cshtml";

    // Check that the selected Viewer Layout file exists, if not, use the default (Table.cshtml)
    IFileInfo layoutFile = this.WebHostEnvironment.ContentRootFileProvider.GetFileInfo($"{DOCUMENT_VIEWER_PATH}{layoutPath}");
    if (!layoutFile.Exists)
    {
      layoutPath = $"ViewerLayouts/Table.cshtml";
    }

    viewModel.Layout = layoutPath;

    viewModel.Documents = (await this.DocumentsManager.List(this.Context.Site, this.Context.Module))
      .Select(document => new ViewModels.Viewer.DocumentInfo()
      {
        Id = document.Id,
        Title = document.Title,
        Description = document.Description,
        Category = document.Category,
        File = document.File,
        SortOrder = document.SortOrder
      }).ToList();

    // Enrich document information with file properties.
    foreach (ViewModels.Viewer.DocumentInfo docInfo in viewModel.Documents)
    {
      if (docInfo.File != null)
      {
        docInfo.File = await this.FileSystemManager.RefreshProperties(this.Context.Site, docInfo.File);
        docInfo.ModifiedDate = docInfo.File.DateModified;
        docInfo.Size = docInfo.File.Size;
      }
    }

    if (!string.IsNullOrEmpty(viewModel.SortKey))
    {
      viewModel.Documents = viewModel.Documents
        // Sort the documents based on the specified sort key and order.
        .IfThenElse
        (
          () => !descending,
          documentList => documentList
            .OrderBy(document => GetSortValue(document, viewModel.SortKey))
            .ThenBy(document => document.Title),
          documentList => documentList
            .OrderByDescending(document => GetSortValue(document, viewModel.SortKey))
            .ThenBy(document => document.Title)
        ).ToList();
    }

    return viewModel;
  }

  private object GetSortValue(ViewModels.Viewer.DocumentInfo document, string sortKey)
  {
    switch (sortKey)
    {
      case nameof(ViewModels.Viewer.DocumentInfo.Title):
        return document.Title;
      case nameof(ViewModels.Viewer.DocumentInfo.Description):
        return document.Description;
      case nameof(ViewModels.Viewer.DocumentInfo.Category):
        return document.Category?.Value;
      case nameof(ViewModels.Viewer.DocumentInfo.ModifiedDate):
        return document.ModifiedDate;
      case nameof(ViewModels.Viewer.DocumentInfo.Size):
        return document.Size;
      default:
        throw new InvalidOperationException($"Invalid sort key {sortKey}.");
    }
  }


}