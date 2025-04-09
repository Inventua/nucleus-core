////using System;
////using System.Collections.Generic;
////using System.Linq;
////using System.Text;
////using System.Threading.Tasks;
////using Nucleus.Abstractions.Models;
////using Nucleus.Abstractions.Managers;
////using Nucleus.Abstractions.Search;
////using Nucleus.Abstractions.Models.FileSystem;
////using Nucleus.Extensions;
////using Nucleus.Extensions.Authorization;
////using Microsoft.Extensions.Logging;
////using Nucleus.Extensions.Logging;
////using Nucleus.ViewFeatures;

////namespace Nucleus.Modules.Maps
////{
////	public class MapsMetaDataProducer : IContentMetaDataProducer
////	{
////    //private ISearchIndexHistoryManager SearchIndexHistoryManager { get; }
////    //private IFileSystemManager FileSystemManager { get; }
////		private MapsManager MapsManager { get; }
////		private IExtensionManager ExtensionManager { get; }
////		private IPageManager PageManager { get; }
////		private IPageModuleManager PageModuleManager { get; }

////		private ILogger<MapsMetaDataProducer> Logger { get; }

////		public MapsMetaDataProducer(MapsManager mapsManager, IPageManager pageManager, IPageModuleManager pageModuleManager, IExtensionManager extensionManager, ILogger<MapsMetaDataProducer> logger)
////		{
////			this.MapsManager = mapsManager;
////			this.ExtensionManager = extensionManager;
////			this.PageManager = pageManager;
////			this.PageModuleManager = pageModuleManager;
////			this.Logger = logger;
////		}

		////public async override IAsyncEnumerable<ContentMetaData> ListItems(Site site)
		////{
		////	// This must match the value in package.xml
		////	Guid moduleDefinitionId = Guid.Parse("28df7ff3-6407-459e-8608-c1ef4181807c");
			
		////	if (site.DefaultSiteAlias == null)
		////	{
		////		this.Logger.LogWarning("Site {0} skipped because it does not have a default alias.", site.Id);
		////	}
		////	else
		////	{
		////		foreach (PageModule module in await this.ExtensionManager.ListPageModules(new Nucleus.Abstractions.Models.ModuleDefinition() { Id = moduleDefinitionId }))
		////		{
		////			Page page = await this.PageManager.Get(module.PageId);

  ////        if (!page.IncludeInSearch)
  ////        {
  ////          Logger?.LogInformation("Skipping documents module on page {pageid}/{pagename} because the page's 'Include in search' setting is false.", page.Id, page.Name);
  ////        }
  ////        else
  ////        {
  ////          foreach (Models.MapMarker document in await this.DocumentsManager.List(site, module))
  ////          {
  ////            SearchIndexHistory historyItem = await this.SearchIndexHistoryManager.Get(site.Id, Models.MapMarker.URN, document.Id);
  ////            if (historyItem == null || historyItem.LastIndexedDate < DocumentModifiedDate(document))
  ////            {
  ////              yield return await BuildContentMetaData(site, page, module, document);
  ////            }
  ////          }
  ////        }
		////		}
		////	}
		////}
    		
    //private static DateTime DocumentModifiedDate(Models.MapMarker mapMarker)
    //{
    //  DateTime? modifiedDate = mapMarker.DateChanged ?? mapMarker.DateAdded;

    //  if (document.File != null && (modifiedDate == null || document.File.DateModified > modifiedDate))
    //  {
    //    modifiedDate = document.File.DateModified;
    //  }

    //  return modifiedDate ?? DateTime.MaxValue;
    //}

    ////  /// <summary>
    ////  /// Return a meta-data entry for the document meta-data
    ////  /// </summary>
    ////  /// <param name="site"></param>
    ////  /// <param name="document"></param>
    ////  /// <returns></returns>
    ////  private async Task<ContentMetaData> BuildContentMetaData(Site site, Page page, PageModule module, Models.MapMarker document)
    ////{      			
    ////	if (page != null && document.File != null)
    ////	{
    ////		string pageUrl = UrlHelperExtensions.RelativePageLink(page);

    ////		ContentMetaData documentContentItem = new()
    ////		{
    ////			Site = site,
    ////			Title = (!String.IsNullOrEmpty(module.Title) ? module.Title : !String.IsNullOrEmpty(page.Title) ? page.Title : page.Name) + (!String.IsNullOrEmpty(document.Title) ? " - " + document.Title : ""),
    ////			Url =  $"{pageUrl}#_{document.Id}",
    ////        Summary = document.Description,
    ////			PublishedDate = document.File.DateChanged.HasValue ? document.File.DateChanged : document.File.DateAdded,
    ////			SourceId = document.Id,
    ////			Scope = Models.MapMarker.URN,
    ////        Type = "Document",
    ////			Roles = await GetViewRoles(page, module),
    ////			ContentType = "application/octet-stream"
    ////		};

    ////		// include the linked file as content
    ////		using (System.IO.Stream responseStream = await this.FileSystemManager.GetFileContents(site, document.File))
    ////		{
    ////        documentContentItem.ContentType = document.File.GetMIMEType(false);

    ////			documentContentItem.Content = new byte[responseStream.Length];
    ////        await responseStream.ReadExactlyAsync(documentContentItem.Content, 0, documentContentItem.Content.Length);
    ////			responseStream.Close();
    ////		}

    ////		return documentContentItem;
    ////	}

    ////	return null;
    ////}

    ////private async Task<List<Role>> GetViewRoles(Page page, PageModule module)
    ////{
    ////  if (module.InheritPagePermissions)
    ////  {
    ////    return
    ////      (await this.PageManager.ListPermissions(page))
    ////        .Where(permission => permission.AllowAccess && permission.IsPageViewPermission())
    ////        .Select(permission => permission.Role).ToList();
    ////  }
    ////  else
    ////  {
    ////    return
    ////      (await this.PageModuleManager.ListPermissions(module))
    ////        .Where(permission => permission.AllowAccess && permission.IsModuleViewPermission())
    ////        .Select(permission => permission.Role).ToList();
    ////  }
    ////}

////	}
////}
