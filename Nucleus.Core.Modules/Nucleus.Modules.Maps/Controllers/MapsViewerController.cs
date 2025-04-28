using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Modules.Maps.MapProviders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Nucleus.Modules.Maps.Controllers
{
  [Extension("Maps")]
  public class MapsViewerController : Controller
  {
    private Context Context { get; }
    private IFileSystemManager FileSystemManager { get; }
    private IEnumerable<MapProvider> MapProviders { get; }
    private MapsManager MapsManager { get; }

    public MapsViewerController(Context Context, IEnumerable<MapProvider> mapProviders, IFileSystemManager fileSystemManager, MapsManager mapsManager)
    {
      this.Context = Context;
      this.MapProviders = mapProviders;
      this.FileSystemManager = fileSystemManager;
      this.MapsManager = mapsManager;
    }

    [HttpGet]
    public async Task<ActionResult> Index()
    {
      return View("Viewer", await BuildViewModel());
    }

    [HttpGet]
    public async Task<ActionResult> RenderMap()
    {
      MapProvider mapProvider = GetMapProvider(this.MapProviders, Models.Settings.GetMapProviderTypeName(this.Context.Module));
      Models.Settings settings = mapProvider.GetSettings(this.Context.Module);
 
      if (settings.MapFileId != Guid.Empty)
      {
        return await RenderStoredMap(mapProvider, settings);
      }
      else
      {
        return await RenderNewMap(mapProvider, settings);
      }
    }

    private async Task<ActionResult> RenderStoredMap(MapProvider mapProvider, Models.Settings settings)
    {
      File mapFile = await this.FileSystemManager.GetFile(this.Context.Site, settings.MapFileId);
      if (mapFile == null)
      {
        // If the file is not available, render the map dynamically.
        return await RenderNewMap(mapProvider, settings);
      }

      DateTime lastModifiedDate = mapFile.DateModified;

      DateTimeOffset? ifModifiedSince = ControllerContext.HttpContext.Request.GetTypedHeaders().IfModifiedSince;
      if (ifModifiedSince.HasValue && ifModifiedSince.Value >= lastModifiedDate)
      {
        return StatusCode((int)System.Net.HttpStatusCode.NotModified);
      }

      Microsoft.AspNetCore.Http.Headers.ResponseHeaders headers = Response.GetTypedHeaders();

      headers.LastModified = lastModifiedDate;
      headers.CacheControl = new Microsoft.Net.Http.Headers.CacheControlHeaderValue
      {
        Public = true,
        MaxAge = TimeSpan.FromDays(30)
      };

      return File(await this.FileSystemManager.GetFileContents(this.Context.Site, mapFile), "image/png");
    }

    private async Task<ActionResult> RenderNewMap(MapProvider mapProvider, Models.Settings settings)
    {
      DateTime? lastModifiedDate = this.Context.Module.DateAdded ?? this.Context.Module.DateChanged;

      DateTimeOffset? ifModifiedSince = ControllerContext.HttpContext.Request.GetTypedHeaders().IfModifiedSince;
      
      if (ifModifiedSince.HasValue && ifModifiedSince.Value >= lastModifiedDate)
      {
        return StatusCode((int)System.Net.HttpStatusCode.NotModified);
      }

      Microsoft.AspNetCore.Http.Headers.ResponseHeaders headers = Response.GetTypedHeaders();

      headers.LastModified = lastModifiedDate;
      headers.CacheControl = new Microsoft.Net.Http.Headers.CacheControlHeaderValue
      {
        Public = true,
        MaxAge = TimeSpan.FromDays(30)
      };

      IEnumerable<Models.MapMarker> mapMarkers = await this.MapsManager.ListMarkers(this.Context.Module);
      return File(await mapProvider.Renderer.RenderMap(settings, mapMarkers), "image/png");
    }

    internal static MapProvider GetMapProvider(IEnumerable<MapProvider> providers, string providerTypeName)
    {
      return providers.Where(provider => provider.GetType().FullName.Equals(providerTypeName)).FirstOrDefault();
    }

    private async Task<ViewModels.Viewer> BuildViewModel()
    {
      MapProvider mapProvider = GetMapProvider(this.MapProviders, Models.Settings.GetMapProviderTypeName(this.Context.Module));
      Models.Settings settings = mapProvider?.GetSettings(this.Context.Module);

      ViewModels.Viewer viewModel = new()
      {
        MapProviderTypeName = Models.Settings.GetMapProviderTypeName(this.Context.Module),
        MapSettings = settings,
        Markers = await this.MapsManager.ListMarkers(this.Context.Module)
      };

      return viewModel;
    }
  }
}