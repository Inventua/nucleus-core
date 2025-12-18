# Routing
Routing in Nucleus refers to the means by which an incoming request is directed to the appropriate 
application endpoint. Endpoints include:

| Type                                     | Description                                                            |
|------------------------------------------|-------------------------------------------------------------|
| Special Routes	                         | Sitemap.xml, Robots.txt and the [health checks](https://www.nucleus-cms.com/manage/operations/health-checks/) routes.  |
| Static Resources	                       | Client-side script (javascript), images, stylesheets (css) and other resources provided by Nucleus core or extensions. |
| Razor Pages                              | Extensions may include Razor Pages. This is not a common use case, but it is supported. |
| Controllers	                             | Controller classes from Nucleus Core, the admin user interface, Extensions, APIs. <br />- Extensions generally implement the MVC pattern, and have one or more controllers.<br />- API controllers provide endpoints for programmatic access to functions provided by Nucleus or an extension. |
| Site Files                               | Resources such as images, documents, videos, or other files which are uploaded to the site. |
| Site Pages	                             | Routes for site pages are specified directly in the Page Editor. |

## Special Routes
Various special routes are implemented by Nucleus core. These are generally implemented using attribute routing on 
controller actions to provide "friendly" route Urls for common functions, like `sitemap.xml`, `robots.txt` and `/_health`. 

## Static Resources
Static resources are files such as javascript, css, images and other files which are served directly to the client browser.
Static resources are often embedded in Nucleus core or in extensions, but can also be deployed as individual files. The route (URL path) for static resources is in the form:

`/resource-path`: for static resources embedded in Nucleus core, or shipped as separate files and stored in the /Resources 
folder. Static files embedded in Nucleus are generally from the Nucleus.Web/Resources folder.

`/extensions/{extension-name}/resource-path`: for static resources embedded in extension assemblies, `resource-path` is the relative path of the file - relative 
to the root of the extension project (your source code). For static files which are deployed as individual files, `resource-path` is the relative path of the file 
within the Extension folder, as specified in the extension manifest (`package.xml`).

Static files can only be served from these folders (and sub folders of the folders specified below): 
- `/Resources`
- `/Extensions`
- `/Shared`
- `/Areas`

## Razor Pages
Razor pages must be located in an Extension folder (a sub-folder of `/Extensions`). The route for a Razor Page can be specified using the
[@page directive](https://learn.microsoft.com/en-us/aspnet/core/blazor/fundamentals/routing). If no route is specified by the `@page` 
directive, the default route for a Razor Page will be in the form:

`[scheme]]://your-server/[extension-name]/[path]`, where:

`[extension]` is the name of your extension folder, and `[path]` is the relative path (relative to your extension 
folder) of the Razor page .cshtml file. 

> If you use a default route for a Razor Page, the default route url does not include "/extensions" and if you 
place your .cshtml files in a `Pages` folder, the route url will include `/Pages`.

## Controllers

### The error handler controller
The error handler controller is called when an unhandled exception occurs. It checks the request headers to 
determine whether the caller expects a JSON or HTML response and prepares a HTTP response containing error 
details. If your site has an error page configured, the error handler controller will redirect to that page 
for HTML requests. 

The error handler controller is automatically registered by Nucleus and is called automatically. The error 
handler controller doesn't have a route (Url).

### Controllers implemented by Extensions
Extensions implement controllers to implement their functionality. By default, extension controllers automatically 
define routes in the form: /extensions/{extension-name}/controller-name/action-name/module-id. 

The BeginNucleusForm and NucleusAction Html Helpers generate Urls which use the default route format. 

Extension controllers can also define routes to controller actions using .net core 
[attribute-based routing](https://learn.microsoft.com/en-us/aspnet/core/mvc/controllers/routing#ar6).

### API controllers
API controllers provide endpoints for programmatic access to functions provided by Nucleus or an extension. By 
convention, API routes start with `/api`. API routes which are implemented by extensions should generally be in the 
form: `/api/{extension-name}/{controller-name}/{action-name}`.

API routes for extensions are not automatically registered by Nucleus. Extension developers should use attribute-based
routing to define API routes for extension API controllers.

### Site Files
Site files are managed by one or more Nucleus [file system providers](https://www.nucleus-cms.com/file-system-providers/). Site 
files are typically static resources such as images, documents, videos, or other files which are uploaded to the 
site. 

File routes start with `/files` and can be in two forms:

|                            |                                                                             |
|----------------------------|-----------------------------------------------------------------------------|
| `/files/{id}`              | `{id}` is the Base-64 encoded id of a database entry in the Files table.      |
| `/files/{provider}/{path}` | `{provider}` is the key of your file system provider and `{path}` is the path to the file within the file system provider's directory structure. |

Use the [FileLink](https://www.nucleus-cms.com/api-documentation/Nucleus.ViewFeatures.xml/Nucleus.ViewFeatures.UrlHelperExtensions/#FileLinkIUrlHelper-File) 
Url helper to generate the Url for a file.

#### Inline file rendering
> When a file is being rendered on-screen, append ?inline=true to the Url, or use one of the overloads of FileLink with an 
"inline" parameter (set to true).

## Site Pages
Site page routes are used to navigate to content on your site. Site pages can have several routes. Site page routes are 
defined in the Nucleus page editor. Site page routes do not have a fixed format, and can be any valid URL path which does 
not clash with other routes. 

Site page routes have the lowest priority when Nucleus is resolving routes. This means that if a site page has a route
which clashes with a static resource, file, controller or other route, the controller route will take precedence.

## Avoiding route clashes
When a route is added to a site page, Nucleus validates that the route does not clash with any existing routes, and 
also that it does not start with any of the reserved route prefixes (/admin, /extensions, /files, /pages, /error-handler, 
/api). 

To avoid route clashes between different extensions or between an extension and the core application, a good 
practise is to use the name of your extension as a prefix for your routes.