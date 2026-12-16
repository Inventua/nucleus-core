# Release Notes

## Version 4.0.0.0
December 2026

### Core Changes

### Multi-Factor Authentication
Added MFA framework to Core & Abstractions. Added Authenticator and email MFA providers to Account extension.

### SMS communication
Add SMS communication framework to Nucleus, along with test implementations for Azure Communications services and Twilio. New interfaces (`ISmsClient`, 
`ISmsClientFactory`, `ISmsSettings`) and classes (`SmsClientBase`, `AzureSmsCommunicationsClient`, `TwilioSmsClient`) have been added to support SMS 
functionality. The existing mail client interfaces have been modified to accommodate SMS, and the `MailSettingsController` now handles both mail 
and SMS settings.

### Docker Images
Added pre-built x64 and amd64 docker images. These can be used for easy setup of evaluation, testing and development environments for Nucleus or could 
serve as a base image which could be modified or use in Kubernetes or other [containerd](https://containerd.io/) or other container runtime environments. 
Refer to the [Set up Nucleus in Docker](https://www.nucleus-cms.com/manage/hosting/docker/) documentation for details.

### Logging/Machine Name
In hosted environments such as Azure App Service, the system's machine name may change over time. Since this name is used in the text file logger's 
file names, inconsistent machine names can lead to fragmented logs. A new configuration setting, [Nucleus:MachineName], allows you to override the 
system-provided machine name with a fixed value. This ensures consistent naming in log files and is also used by OpenTelemetry as the service 
instance ID. Additionally, site administrators can use this setting to control the machine name used by Nucleus for any other purpose.

#### Updated Library Components
- Updated BootStrap (to 5.3.7), TinyMCE (to 7.9.1), Monaco Editor (to 0.52.2).
- Replaced Google (deprecated) "Material Icons" font with (new) "Material Symbols".

#### Content Security Policy
Implemented automatic [Content Security Policy](https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/CSP) header generation. Content Security Policy (CSP) 
is a web browser feature that helps to prevent or minimize the risk of certain types of security threats. 

The automatically-generated header value adds instructions to allow use of fonts, scripts, stylesheets and images which are hosted by Nucleus or by any 
configured file system provider (Azure Blob Storage, Amazon S3), and to prevent use of any other resources. 
Extensions can add allowed sources by using the AddAllowedSource Html helper. Content Security 
Policy reporting is enabled by default - browsers automatically report errors back to your site, and they are logged as warnings. 

The use of inline styles is prevented by Content Security Policy. The HTML editor has been updated to always use CSS classes rather than inline styles.

**Automatic Content Security Policy is enabled by default.** 
You can override CSP header values and enable "Report Only" mode in configuration files. 
See [https://www.nucleus-cms.com/configuration-reference/#nucleussecurityheaderoptions](https://www.nucleus-cms.com/configuration-reference/) for details.

#### Anti-Forgery Protection
Enabled anti-forgery token validation globally. Controllers and actions which do not expect or validate an anti-forgery token (like API controllers) can 
disable anti-forgery token validation for specific controllers and actions using the AspNet .Core [IgnoreAntiForgeryToken] attribute. If 
the anti-forgery token is not supplied or is invalid (and [IgnoreAntiForgeryToken] is not applied), any request to a controller or action will return a 
400 Bad Request response with no message.

#### Packaging

##### Extension Package Signing
Package signing tools have been added to Nucleus developer tools, and signature validation warnings were added to the Extensions Installer.
> Extensions updated to the Store are automatically signed by the store if they are not already signed.
> Developer signing certificates can be expensive, so we know that not all developers will be able to sign their extensions. Signature validation does 
not prevent installation of unsigned extensions, it just displays a warning prompting the user to ensure that they trust the source of the extension package.

#### Resource Monitoring
Created ResourceMonitorService to collect and calculate CPU and memory usage for use in log messages and the System Information page. This replaces 
the Microsoft ResourceMonitorService, which was deprecated in .NET 9.

### Text Editor 
- Updated TinyMCE implementation to include CSS for BootStrap, shared.css and forms.css so that classes are applied in the editor.
- Added upload button to the Nucleus "Insert Image" plugin for the TinyMCE editor.
- Updated Images plugin to handle an existing (selecte) IMG element by showing the selected file in the popup dialog.
- Updated TinyMce initialization to prevent table and other options which produce inline styles, which are not supported by default content-security-policy
- Modified align left/center/right formats - removed "img" from selectors so that the formatting class is applied to the wrapper (normally a div).
- Added spacing/borders plugin.

### Sites

Added site "disabled" property, added a "disable" button to the site editor.  Added checks for disabled sites in routing, health checks, indexing, telemetry.

Fixes to authentication, session management to use unique cookie names and cache keys for sites which share the same host name but run on a different 
port (browser cookie isolation does not differentiate between sites with different ports). Fixed menu item caching to include site id in the cache key 
for system administrator users.

General improvements to "new site" functionality.

#### Site Groups
Implemented Site Groups. Site groups have a "Primary" site, which hosts the site group users, roles and user profile properties. Site which are assigned 
to the site group do not have their own users and roles, they share them with the Primary Site.

### Roles
Implemented ability to disable roles. Disabled roles can have users and permissions assigned, but when permissions are checked, they are ignored for 
disabled roles. Added on-screen elements to highlight disabled roles in permission settings user interface for pages, modules, files and forums.


 
### Admin User Interface

#### General
Added Help icon to the top-right of the Admin user interface, and to popup dialogs for modules and control panel extensions. 
Implemented "Dark Mode" for the Admin user interface. Dark Mode/Light mode is toggled using a button at the top of the Admin control panel sidebar.
Added highlighting for required fields. Required fields are highlighed with an orange margin on the right-hand side of the input control.

#### Extensions Manager
Added the ability to install multiple extensions at once. Users can select multiple extension packages and install them at once, so that they 
don't have to wait for server restarts in between each update.
Added extension signature validation and warning messages.

#### Page Editor

##### Route Validation
Enhanced validation of page routes by checking that the route path does not clash with any registered endpoints. This helps to avoid page routes 
being set which clash with fixed API or custom extension routes.

#### User Manager

##### User Profile Properties
In Nucleus, site administrators can add user profile properties. The Admin user editor and the "Signup" and "User Profile" modules display input controls for the 
properties which have been configured. In previous versions, user profile properties were configured in configuration (json) files. In version 4 configuration of 
user profile properties has been moved to the Site Admin user interfacem in the "User Settings" tab. Administrators can manage user profile properties and their 
required, validation, data type and labels in the Admin user interface.

###### Filters
Added new options to the User Editor filter popup. Administrators can filter the user list by registered date, most recent login date, approved date and 
verification date, in addition to the previously-existing approved and verified status and role.

### Extensions

#### Content Modules (TextHtml, Static Content, Multi-Content, Accept Terms)

##### Token Replacements
An extensible token replacement system has been added, along with a default token replacer which provides token replacement for DateTime, Site, Page, User 
and Connection values. Token replacement has been implemented in the Text/Html, Static Content, Multi-Content and Accept Terms modules.

#### Bing Custom Search Extension
[Microsoft has retired the Bing Custom Search API service](https://learn.microsoft.com/en-us/lifecycle/announcements/bing-search-api-retirement). Since 
the Nucleus Bing Custom Search extension relies on this API, and it will no longer function after August 11th, the Bing Custom Search Extension has been removed.

#### IndexNow Extension [New]
The IndexNow Extension for Nucleus is a new extension which automatically submits URLs to search engines using the 
[IndexNow protocol](https://www.indexnow.org/). IndexNow is supported by Microsoft Bing, Naver, Seznam.cz, Yandex, Yep (but not Google). Refer 
to the IndexNow Extension for Nucleus [Documentation](https://www.nucleus-cms.com/other-extensions/indexnow/) for details.

#### Data Viewer Module [New]
The Data Viewer module retrieves data from a database, Http request or file and displays it in a 
table or tile layout. Source data from Http requests and files can be in Json, XML, CSV or Excel format. 

#### Maps Module [New]
The maps modules displays a static map determined by the latitude and longitude. The Maps module supports both Azure Maps and Google 
Maps. You can specify the map center point, zoom, width and height, and whether to show a marker on the map. The rendered image can be 
downloaded and saved to a file provider to reduce the volume of requests made to the APIs and in most cases, improve performance.
[Documentation](https://www.nucleus-cms.com/documentation/modules/maps/)

#### Load Balancing Extension [New]
The **Load Balancing Extension for Nucleus** monitors changes to module settings and content, and ensures cache consistency across all web 
servers in a load-balanced environment by broadcasting update notifications to each node in the web farm.

#### Google Cloud File System Provider [New]
Allows you to use the [Google Cloud Storage service](https://cloud.google.com/storage) with Nucleus.

#### Sharepoint File System Provider [New]
Allows you to use files stored in [Microsoft SharePoint](https://www.microsoft.com/en-au/microsoft-365/sharepoint/collaboration) with Nucleus.

In most cases, the SharePoint File System Provider will be used as a secondary file system provider, with one of the other File System Providers used 
as your main File System Provider. The SharePoint File System Provider would be used to provide access to files which are stored in SharePoint, so that 
you are not duplicating files in multiple locations.

#### Accounts Module
fix: Added site user registration options check to Signup action.


### Developer Tools

#### Package Signing
Refer to the "Package Signing" section of the [Extension Packaging Documentation](https://www.nucleus-cms.com/developer/packaging/) 
for details.

#### Blazor 
Starting with .NET 9, compiled Blazor WebAssembly (.wasm) files now include a "signature" suffix (an encoded string) in their 
filenames. In earlier versions, the extensions build script (module.build.targets) used the MSBuild XmlPeek task to read package.xml 
to determine which assemblies to include in the package. This process has now been replaced by a new MSBuild task, GetPackageAssemblies, 
which reads package.xml, then detects and substitutes the .wasm filenameswith suffixes during the build, ensuring that the correct 
files are included in the install package. The version of package.xml inside the package zip file is also updated with the correct 
wasm file names.
