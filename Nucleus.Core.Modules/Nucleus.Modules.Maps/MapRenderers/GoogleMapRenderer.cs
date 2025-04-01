using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Modules.Maps.Models;

namespace Nucleus.Modules.Maps.MapRenderers;

public class GoogleMapRenderer : IMapRenderer
{
  private Site Site { get; }
  private IHttpClientFactory HttpClientFactory { get; }

  public GoogleMapRenderer(Context context, IHttpClientFactory httpClientFactory)
  {
    this.Site = context.Site;
    this.HttpClientFactory = httpClientFactory;
  }

  public async Task<Stream> RenderMap(Settings settings, List<MapMarker> additionalMarkers)
  {
    return await RenderGoogleMap(settings.GetApiKey(this.Site), settings.Zoom, settings.Longitude, settings.Latitude, settings.Height, settings.Width, (settings as GoogleMapSettings)?.MapType ?? GoogleMapSettings.MapTypes.Roadmap, (settings as GoogleMapSettings).Scale, (settings as GoogleMapSettings).ShowMarker, additionalMarkers);
  }

  private async Task<System.IO.Stream> RenderGoogleMap(string apiKey, int zoom, double longitude, double latitude, int height, int width, Models.GoogleMapSettings.MapTypes mapType, int scale, Boolean showMarker, List<MapMarker> additionalMarkers)
  {    
    // https://developers.google.com/maps/documentation/maps-static/start
    Dictionary<string, object> parameters = new()
    {
      { "center", $"{latitude},{longitude}" },
      { "zoom", zoom },
      { "size", $"{width}x{height}" },
      { "maptype", mapType.ToString().ToLower() },
      { "scale", scale }
    };

    if (showMarker)
    {
      //parameters.Add("markers", $"color:red|{latitude},{longitude}");

      string markers = $"color:red|{latitude},{longitude}{BuildMarkers(additionalMarkers)}";

      parameters.Add("markers", $"{markers}");
    }


    HttpClient httpClient = this.HttpClientFactory.CreateClient();

    HttpRequestMessage request = new(HttpMethod.Get, new System.Uri($"https://maps.googleapis.com/maps/api/staticmap?{BuildParameters(parameters)}&key={apiKey}"));

    HttpResponseMessage response = await httpClient.SendAsync(request);

    response.EnsureSuccessStatusCode();

    return await response.Content.ReadAsStreamAsync();
  }

  private static string BuildMarkers(List<MapMarker> additionalMarkers)
  {
    //string size;
    //string color;
    //string label;
    string markerParameters = "";
    List<string> markerStyles = [];

    // refer to https://developers.google.com/maps/documentation/maps-static/start#Markers for the format of the markers
    if (additionalMarkers.Count > 0)
    {
      foreach (MapMarker mapMarker in additionalMarkers)
      {
        BuildMarkerParameter(markerStyles, nameof(mapMarker.Size), mapMarker.Size);
        BuildMarkerParameter(markerStyles, nameof(mapMarker.Color), mapMarker.Color?.Replace("#", "0x"));
        BuildMarkerParameter(markerStyles, nameof(mapMarker.Label), mapMarker.Label);
        
        // marker styles are in the form: size:tiny/mid/small|color:0xnnnnnn|label:character|latitude,longitude
        markerParameters += String.Join("%7C", markerStyles, string.Join(",", mapMarker.Latitude, mapMarker.Longitude));
        //markerParameters += System.Web.HttpUtility.UrlEncode(string.Join("|", size, color, label, mapMarker.Latitude, mapMarker.Longitude);
      }
    }

    return markerParameters;
  }

  private static void BuildMarkerParameter(List<string> markerStyles, string propertyName, string value)
  {
    if (!string.IsNullOrEmpty(value))
    {
      markerStyles.Add( $"{propertyName.ToLower()}:{value}");
    }
  }

  private static string BuildParameters(Dictionary<string, object> parameters)
  {
    return string.Join("&", parameters.Select(parameter => $"{parameter.Key}={parameter.Value}"));
  }
}
