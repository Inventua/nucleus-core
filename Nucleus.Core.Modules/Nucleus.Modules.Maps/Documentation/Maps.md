## Maps Module
The maps modules displays a static map determined by the latitude and longitude.

Some settings are provider-specific.

For Azure, visit [Azure Maps Render client library](https://learn.microsoft.com/en-us/dotnet/api/overview/azure/maps.rendering-readme) for more information.

For Google, visit [Google Maps Static API](https://developers.google.com/maps/documentation/maps-static/start) for more information on the settings.

![Maps Settings](mapssettings.png)

## Settings
Users can select the map providers (Azure or Google) to use, control the size of the image and the level of zoom. The rendered image can be downloaded and saved to a file provider to reduce the volume of
requests made to the APIs and in most cases, improve performance.

The settings page provides a geocoding feature to retrieve the coordinates of an address entered by the user. It will query the geocoding API of the selected map provider and set the latitude and longitude.
The accuracy of the coordinates is dependent on the address entered.

{.table-25-75}
|                        |                                                                                      |
|------------------------|--------------------------------------------------------------------------------------|
| API Key                | Your service API key. Get the API Key from the Azure Portal or Google Console. |
| Save to                | Location of folder/file name of the image to download and save.  |
| Latitude               | Latitude coordinate value of the map. Based on the distance from the prime meridian (Greenwich Meridian). |
| Longitude              | Longitude coordinate value of the map. Based on the distance from the prime meridian (Greenwich Meridian). |
| Zoom Level             | Zoom level of the map. |
| Width                  | Horizontal dimension size of the map image. |
| Height                 | Vertical dimension size of the map image. |
| Show Marker            | Marker displayed on the center of the map image. |


### Azure 

#### API Key (Azure Portal)
Create an Azure Maps Account in [Azure Portal](https://portal.azure.com/). Once it has been provisioned, view the service details in 
Azure Portal and click `Settings` \ `Authentication` to view your keys.


#### Settings
The `Azure Maps` settings provides an alternative authentication method. The client id will only be used if the API Key is not set.

{.table-25-75}
|                   |                                                                                      |
|-------------------|--------------------------------------------------------------------------------------|
| Client ID         | (Optional) Unique identifier from Azure Portal.   |


### Google 

#### API Key (Google Cloud)
You will need to create credentials in the form of an API key to access the Maps Static API service. The API key can be created by using the 
[Google Cloud console](https://console.cloud.google.com/apis/credentials). Maps Static API service requires billing information to be set up
before use.


#### Settings
The `Google Maps` service has additional settings.

{.table-25-75}
|                   |                                                                                      |
|-------------------|--------------------------------------------------------------------------------------|
| Map Type          | (Optional) Type of rendered image. Selected values are roadmap (default), satellite, terrain and hybrid. |
| Scale             | (Optional) Resolution of the rendered image. Can be set to either 1 (default) or 2 (higher resolution). |

![Marker List](maps-marker-list.png)


### Marker list
Additional markers can be placed on the map to highlight points of interest.

Users can use the geocoding feature to pin markers on the map. Markers can be customized by the size, color and a label.

> Markers might not appear if the location is outside the map visible's range.

The limit for the number of markers are determined by the map providers. Refer to the API links of the map provider for more information on the limits and conditions
for displaying markers.

{.table-25-75}
|                   |                                                                                      |
|-------------------|--------------------------------------------------------------------------------------|
| Latitude          | Latitude coordinate value of the marker. Based on the distance from the prime meridian (Greenwich Meridian). |
| Longitude         | Longitude coordinate value of the marker. Based on the distance from the prime meridian (Greenwich Meridian). |
| Size              | (Optional) Size of the marker with values ranging from tiny, small and normal. |
| Color             | (Optional) Color of the marker represented as a hexidecimal value. |
| Label             | (Optional) Denoted as a single upper alphanumeric character ([A-Z0-9]) on the marker. |
| Legend            | (Optional) Color coded for point of interest markers. |
| Legend Heading    | (Optional) Header text of the legend. |
