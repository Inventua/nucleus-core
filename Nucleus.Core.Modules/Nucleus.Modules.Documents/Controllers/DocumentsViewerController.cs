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

/// <summary>
/// Controller for the end-user view.
/// </summary>
[Extension("Documents")]
public class DocumentsViewerController : Controller
{
  /// <summary>
  /// Path to the Documents Viewer Layouts folder.
  /// </summary>
  /// <remarks>
  /// New Viewer Layouts can be added in this folder by this or other extensions.
  /// </remarks>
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
    return View("Viewer", await BuildViewModel(sortkey, descending ));
  }

  private async Task<ViewModels.Viewer> BuildViewModel(string sortkey, Boolean? descending)
  {
    ViewModels.Viewer viewModel = new();

    viewModel.GetSettings(this.Context.Module);

    viewModel.SortKey = !String.IsNullOrEmpty(sortkey) ? sortkey : viewModel.DefaultSortOrder;
    viewModel.SortDescending = descending.HasValue ? descending.Value : viewModel.DefaultSortDescending;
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
      // Sort the documents based on the selected sort key and order.
      viewModel.Documents = viewModel.Documents
        .OrderBy
        (
          viewModel.SortDescending,
          documentList => documentList
            .OrderByDescending(document => GetSortValue(document, viewModel.SortKey)),
          documentList => documentList
            .OrderBy(document => GetSortValue(document, viewModel.SortKey))
        )
        .ThenBy(document => document.Title)
        .ToList();
    }

    return viewModel;
  }

  private static object GetSortValue(ViewModels.Viewer.DocumentInfo document, string sortKey)
  {
    return sortKey switch
    {
      nameof(ViewModels.Viewer.DocumentInfo.Title) => document.Title,
      nameof(ViewModels.Viewer.DocumentInfo.Description) => document.Description,
      nameof(ViewModels.Viewer.DocumentInfo.Category) => document.Category?.Value,
      nameof(ViewModels.Viewer.DocumentInfo.ModifiedDate) => document.ModifiedDate,
      nameof(ViewModels.Viewer.DocumentInfo.Size) => document.Size,
      nameof(ViewModels.Viewer.DocumentInfo.SortOrder) => document.SortOrder,
      _ => throw new InvalidOperationException($"Invalid sort key {sortKey}."),
    };
  }


}