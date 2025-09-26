using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.Models;

namespace Nucleus.Modules.DataViewer.DataSources.WebApi;

[Extension("DataViewer")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
public class DataViewerWebApiSettingsController : Controller
{
  private IEnumerable<IDataSource> DataSources { get; }
  private Context Context { get; }
  public DataViewerManager DataViewerManager { get; private set; }
  private Nucleus.Abstractions.Conversion.ITokenReplacementHandler TokenReplacementHandler { get; }

  public DataViewerWebApiSettingsController(Context context, IEnumerable<IDataSource> dataSources, DataViewerManager dataViewerManager, Nucleus.Abstractions.Conversion.ITokenReplacementHandler tokenReplacementHandler)
  {
    this.Context = context;
    this.DataSources = dataSources;
    this.DataViewerManager = dataViewerManager;
    this.TokenReplacementHandler = tokenReplacementHandler;
  }

  /// <summary>
  /// Add a new (empty) header row to the end of the Http headers list.  This is only valid for the WebApi data source.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public ActionResult AddHeader(ViewModels.Settings viewModel)
  {
    DataSources.WebApi.WebApiDataSourceSettings settings = viewModel.DataSourceSettings as DataSources.WebApi.WebApiDataSourceSettings;
    if (settings != null)
    {
      settings.Headers = settings.Headers
        .Append(new())
        .ToList();
    }

    return View("/Extensions/DataViewer/DataSources/WebApi/_Headers.cshtml", settings);
  }

  /// <summary>
  /// Download the raw data from the Web Api endpoint, using the current settings and parameters.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
  public async Task<ActionResult> Download(ViewModels.Settings viewModel)
  {
    DataSources.WebApi.WebApiDataSourceSettings settings = viewModel.DataSourceSettings as DataSources.WebApi.WebApiDataSourceSettings;
    if (settings != null)
    {
      IDataSource dataSource = this.DataSources
      .Where(source => source.GetType().ShortTypeName() == viewModel.DataSourceType)
      .FirstOrDefault();

      if (dataSource != null)
      {
        // get parameters
        Dictionary<string, object> parameterValues = [];

        List<Parameter> parameters = (await this.DataViewerManager.ListParameters(this.Context.Module));

        foreach (Parameter parameter in parameters.Where(parm => !parm.IsDeleted))
        {
          parameterValues.Add(parameter.Key, parameter.GetParameterValue(HttpContext.Request, this.TokenReplacementHandler));
        }

        await dataSource.UseSettings(settings);
        System.Net.Http.HttpResponseMessage response = await (dataSource as WebApiDataSource).GetRawData(parameterValues);

        if (response != null)
        {
          // determine mime type
          string mimeType = response.Content.Headers.ContentType?.MediaType;
          if (mimeType == null || mimeType == "application/octet-stream")
          {
            new FileExtensionContentTypeProvider().TryGetContentType(response.Content.Headers.ContentDisposition.FileName, out mimeType);
          }

          // return the response stream as a file download
          byte[] downloadBuffer = await response.Content.ReadAsByteArrayAsync();
          string contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
          string fileName = "data-viewer" + GetFileExtension(mimeType);

          if (response.Content.Headers.ContentDisposition != null && !String.IsNullOrEmpty(response.Content.Headers.ContentDisposition.FileNameStar))
          {
            fileName = response.Content.Headers.ContentDisposition.FileNameStar;
          }
          else if (response.Content.Headers.ContentDisposition != null && !String.IsNullOrEmpty(response.Content.Headers.ContentDisposition.FileName))
          {
            fileName = response.Content.Headers.ContentDisposition.FileName;
          }

          return File(downloadBuffer, mimeType, fileName);
        }
      }
    }
    return BadRequest();
  }

  private string GetFileExtension(string mimeType)
  {
    return new FileExtensionContentTypeProvider().Mappings
      .Where(mapping => mapping.Value == mimeType)
      .FirstOrDefault()
      .Key;
  }
}
