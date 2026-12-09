using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Conversion;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Abstractions.Models.TaskScheduler;
using Nucleus.Abstractions.Search;
using Nucleus.Core.EventHandlers;
using Nucleus.Core.FileSystemProviders;
using Nucleus.Core.Layout;
using Nucleus.Core.Logging;
using Nucleus.Core.Plugins;
using Nucleus.Core.Services.Conversion;
using Nucleus.Core.Services.Tokens;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;

namespace Nucleus.Core;

public static class CoreServiceExtensions
{
  /// <summary>
  /// Cache settings for static files.
  /// </summary>
  internal static Microsoft.Net.Http.Headers.CacheControlHeaderValue STATIC_FILES_CACHE_CONTROL = new()
  {
    Public = true,
    MaxAge = TimeSpan.FromDays(30)
  };
  
  private const string SETTING_AZURE_APP_SERVICE_ALWAYSON_MIDDLEWARE_ENABLED = "Nucleus:AzureAppServiceAlwaysOnMiddleware:Enabled";

  /// <summary>
  /// Add and configure security headers middleware.
  /// </summary>
  /// <param name="services"></param>
  /// <param name="configuration"></param>
  /// <returns></returns>
  public static IServiceCollection AddSecurityHeadersMiddleware(this IServiceCollection services, IConfiguration configuration)
  {
    // Register action & post-configuration for security header options 
    AddOption<SecurityHeaderOptions>(services, configuration, SecurityHeaderOptions.Section);

    // Add middleware
    services.AddSingleton<SecurityHeadersMiddleware>();

    // We listen for Page/PageModule updates in the SecurityHeadersMiddleware, so that we can clear the cache, so we need to register
    // it as a singleton system event handler for each combination of those events.
    services.AddSingleton<ISingletonSystemEventHandler<Page, Create>>( services => { return services.GetRequiredService<SecurityHeadersMiddleware>(); });
    services.AddSingleton<ISingletonSystemEventHandler<Page, Update>>(services => { return services.GetRequiredService<SecurityHeadersMiddleware>(); });

    services.AddSingleton<ISingletonSystemEventHandler<PageModule, Create>>( services => { return services.GetRequiredService<SecurityHeadersMiddleware>(); });
    services.AddSingleton<ISingletonSystemEventHandler<PageModule, Update>>(services => { return services.GetRequiredService<SecurityHeadersMiddleware>(); });

    return services;
  }

  public static IServiceCollection AddIISServerOptions(this IServiceCollection services, IConfiguration configuration)
  {
    services.Configure<IISServerOptions>(configuration.GetSection("IISServerOptions")); 
    return services;
  }

  public static IServiceCollection ConfigureIISRequestSize(this IServiceCollection services, long? maxRequestSizeValue)
  {
    services.Configure<IISServerOptions>(options => { options.MaxRequestBodySize = maxRequestSizeValue; });
    return services;
  }


  /// <summary>
  /// Configure Forwarded Headers middleware, if enabled 
  /// </summary>
  /// <param name="services"></param>
  /// <param name="configuration"></param>
  /// <returns></returns>
  public static IServiceCollection AddForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
  {
    Nucleus.Abstractions.Models.Configuration.ForwardedHeaders forwardedHeadersOptions = new();
    configuration.GetSection(Nucleus.Abstractions.Models.Configuration.ForwardedHeaders.Section).Bind(forwardedHeadersOptions, options => options.BindNonPublicProperties = true);

    if (forwardedHeadersOptions?.Enabled == true)
    {
      services.Logger().LogInformation("Adding Forwarded Headers");
      services.Configure<ForwardedHeadersOptions>(options =>
      {
        options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.All;

        if (forwardedHeadersOptions.KnownProxies != null)
        {
          foreach (string knownProxy in forwardedHeadersOptions.KnownProxies)
          {
            if (IPAddress.TryParse(knownProxy, out IPAddress proxyAddress))
            {
              options.KnownProxies.Add(proxyAddress);
            }
            else
            {
              services.Logger().LogCritical("ForwardedHeaders:KnownProxies entry '{knownProxy}' is not a valid IP address, ignored.", knownProxy);
            }
          }
        }

        if (forwardedHeadersOptions.KnownNetworks != null)
        {
          foreach (Nucleus.Abstractions.Models.Configuration.ForwardedHeaders.KnownNetwork knownNetwork in forwardedHeadersOptions.KnownNetworks)
          {
            if (IPAddress.TryParse(knownNetwork.Prefix, out IPAddress knownNetworkAddress))
            {
              options.KnownNetworks.Add(new(knownNetworkAddress, knownNetwork.PrefixLength));
            }
            else
            {
              services.Logger().LogCritical("ForwardedHeaders:KnownNetworks entry '{knownNetwork}' is not a valid IP address, ignored.", knownNetwork.Prefix);
            }
          }
        }

        Boolean isRunningInAzureAppService = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("HOME")) && !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"));
        if (isRunningInAzureAppService)
        {
          // in testing, we've seen Azure App service do multiple redirects that end up with our ...azurewebsites.net domain, when the
          // HTTP request was for our "real" custom domain. This causes problems with the base-uri setting in
          // SecurityHeadersMiddleware/GenerateContentSecurityPolicy, because it uses the wrong host name, so we have to remove the
          // limit on the number of redirects that are allowed, so we go all the way back to the originally-requested host name.
          options.ForwardLimit = null;

          if (forwardedHeadersOptions.KnownProxies.Count == 0 && forwardedHeadersOptions.KnownNetworks.Count == 0)
          {
            // in Azure App Service, we have to assume that forwarded headers are coming from the Azure load balancer & trust all
            // proxies and networks by default, because we don't know the identity of their proxies and load balancers. The NET core
            // default is to have a KnownNetworks entry for 127.0.0.1 and a KnownProxies entry for ::1, which we must remove
            // to "trust all".
            options.KnownProxies.Clear();
            options.KnownNetworks.Clear();
          }
        }
        else
        {
          if (forwardedHeadersOptions.KnownProxies.Count == 0 && forwardedHeadersOptions.KnownNetworks.Count == 0)
          {
            services.Logger().LogWarning("Forwarded headers are enabled, but there are no KnownNetworks or KnownProxies configured. Forwarded headers which are received from servers that are not in the KnownNetworks or KnownProxies list are 'unknown', and the forwarded headers are ignored.");
          }
        }
      });
    }

    return services;
  }

  /// <summary>
  /// Add content converters.
  /// </summary>
  /// <param name="services"></param>
  /// <param name="configuration"></param>
  /// <returns></returns>
  public static IServiceCollection AddConverters(this IServiceCollection services)
  {
    services.AddSingleton<Nucleus.Abstractions.Conversion.IContentConverter, BasicContentConverter>();
    services.AddSingleton<IContentConverterFactory, ContentConverterFactory>();

    services.AddScoped<ITokenReplacementHandler, TokenReplacementHandler>();
    services.AddScoped<ITokenReplacer, Nucleus.Core.Services.Tokens.CoreTokenReplacer>();

    return services;
  }

  /// <summary>
  /// Add and configure default cache middleware.
  /// </summary>
  /// <param name="services"></param>
  /// <param name="configuration"></param>
  /// <returns></returns>
  public static IServiceCollection AddDefaultCacheMiddleware(this IServiceCollection services, IConfiguration configuration)
  {
    // Add middleware
    services.AddSingleton<DefaultNoCacheMiddleware>();
    return services;
  }

  /// <summary>
  /// Add and configure default cache middleware.
  /// </summary>
  /// <param name="services"></param>
  /// <param name="configuration"></param>
  /// <returns></returns>
  public static IServiceCollection AddAzureAppServiceAlwaysOnMiddleware(this IServiceCollection services, IConfiguration configuration)
  {
    if (!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME")) )
    {
      if (configuration.GetValue<bool?>(SETTING_AZURE_APP_SERVICE_ALWAYSON_MIDDLEWARE_ENABLED) == false)
      {
        services.Logger().LogInformation("Azure Azure App Service AlwaysOn Middleware was not added because it is disabled in the configuration [{key}].", SETTING_AZURE_APP_SERVICE_ALWAYSON_MIDDLEWARE_ENABLED);
      }
      else
      { // Add middleware
        services.AddSingleton<AzureAppServiceAlwaysOnMiddleware>();
      }
    }
    else
    {
      services.Logger().LogInformation("Azure Azure App Service AlwaysOn Middleware was not added because Nucleus is not running in an Azure App Service [the WEBSITE_SITE_NAME environment variable is not set].");
    }
    return services;
  }


  /// <summary>
  /// Add and configure Nucleus folder options
  /// </summary>
  /// <param name="services"></param>
  /// <param name="configuration"></param>
  /// <returns></returns>
  public static IServiceCollection AddFolderOptions(this IServiceCollection services, IConfiguration configuration)
  {
    // Register action & post-configuration for folder options (as normal)
    AddOption<FolderOptions>(services, configuration, FolderOptions.Section);
    services.ConfigureOptions<ConfigureFolderOptions>();

    return services;
  }

  /// <summary>
  /// Add core service "manager" classes to the dependency injection services collection
  /// </summary>
  /// <param name="services"></param>
  /// <returns></returns>
  public static IServiceCollection AddNucleusCoreServices(this IServiceCollection services, IConfiguration configuration)
  {
    services.AddNucleusLayout();

    services.AddOption<MachineOptions>(configuration, MachineOptions.Section);

    // General-use services 
    services.AddSingleton<Nucleus.Abstractions.Models.Application>();

    services.AddSingleton<IEventDispatcher, Services.EventDispatcher>();
    services.AddTransient<IMailClientFactory, Mail.MailClientFactory>();
    services.AddTransient<ISmsClientFactory, Mail.SmsClientFactory>();

    services.AddTransient<Abstractions.IPreflight, Nucleus.Core.Services.Preflight>();
    services.AddSingleton<Abstractions.IRestApiClient, Services.RestApiClient>();
    services.AddSingleton<ICacheManager, Managers.CacheManager>();

    // Extension managers
    services.AddSingleton<ILayoutManager, Managers.LayoutManager>();
    services.AddSingleton<IContainerManager, Managers.ContainerManager>();
    services.AddSingleton<IExtensionManager, Managers.ExtensionManager>();

    // Model managers (services)
    services.AddSingleton<ISiteGroupManager, Managers.SiteGroupManager>();
    services.AddSingleton<ISiteManager, Managers.SiteManager>();
    services.AddSingleton<IPageManager, Managers.PageManager>();
    services.AddSingleton<IPageModuleManager, Managers.PageModuleManager>();
    services.AddSingleton<IUserManager, Managers.UserManager>();

    services.AddSingleton<IRoleManager, Managers.RoleManager>();
    services.AddSingleton<IRoleGroupManager, Managers.RoleGroupManager>();
    services.AddSingleton<IMailTemplateManager, Managers.MailTemplateManager>();
    services.AddSingleton<ISessionManager, Managers.SessionManager>();

    services.AddSingleton<IScheduledTaskManager, Managers.ScheduledTaskManager>();
    services.AddSingleton<IListManager, Managers.ListManager>();

    services.AddSingleton<IFileSystemManager, Managers.FileSystemManager>();
    services.AddSingleton<IContentManager, Managers.ContentManager>();
    services.AddSingleton<IPermissionsManager, Managers.PermissionsManager>();

    services.AddSingleton<IApiKeyManager, Managers.ApiKeyManager>();
    services.AddSingleton<IOrganizationManager, Managers.OrganizationManager>();
    services.AddSingleton<IExtensionsStoreManager, Managers.ExtensionsStoreManager>();

    services.AddSingleton<ISearchIndexHistoryManager, Search.SearchIndexHistoryManager>();

    // Search
    services.AddTransient<IContentMetaDataProducer, Search.PageMetaDataProducer>();
    services.AddTransient<IContentMetaDataProducer, Search.FileMetaDataProducer>();

    // Built-in Event handlers
    services.AddCoreEventHandlers();

    // Built-in file system providers
    services.AddFileSystemProviders(configuration);

    // Scheduler
    services.AddSingleton<Abstractions.Models.TaskScheduler.RunningTaskQueue>();

    // We add the task scheduler separately as a singleton so that we can use the same instance when also adding it as both a 
    // IHostedService and ISystemEventHandler.  The Task scheduler implements ISystemEventHandler in order to immediately 
    // re-evaluate a scheduled task after it has been updated/changed.
    services.AddSingleton<Services.TaskScheduler>();
    services.AddHostedService<Services.TaskScheduler>(serviceProvider => serviceProvider.GetRequiredService<Services.TaskScheduler>());
    services.AddSingleton<ISingletonSystemEventHandler<ScheduledTask, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Update>>(serviceProvider => serviceProvider.GetRequiredService<Services.TaskScheduler>());

    // config options
    services.AddOption<ResourceFileOptions>(configuration, ResourceFileOptions.Section);
    services.AddOption<PasswordOptions>(configuration, PasswordOptions.Section);
    services.AddOption<HtmlEditorOptions>(configuration, HtmlEditorOptions.Section);
    services.AddOption<StoreOptions>(configuration, StoreOptions.Section);

    services.ConfigureOptions<ConfigureStoreOptions>();

    return services;
  }

  public static void AddOption<T>(this IServiceCollection services, IConfiguration configuration, string key) where T : class, new()
  {
    services.Configure<T>(configuration.GetSection(key), binderOptions => binderOptions.BindNonPublicProperties = true);
  }

  /// <summary>
  /// Adds a configuration provider which replaces environment variables in configuration values with environment variable values. The
  /// environment variable token is expressed in the form: %ENVIRONMENT_VARIABLE_NAME%. This method must be called after adding all other
  /// configuration providers, so that the configuration values that it contributes take precedence over all others.
  /// </summary>
  /// <param name="builder"></param>
  /// <returns></returns>
  public static IConfigurationBuilder ExpandEnvironmentVariables(this IConfigurationBuilder builder)
  {
    // Load values from previously added configuration sources, replace tokens which represent environment variables with environment
    // variable vaues. This operation must take place before adding the ExpandEnvironmentVariablesConfigurationSource, otherwise it 
    // causes infinite recursion & a stack overflow.
    Dictionary<string, string> settings = [];

    // build configuration settings so we can iterate through them. This has the downside of calling build.Build twice (once here, and
    // once when the "real" call to populate configuration classes takes place), but has the benefit of working automatically with *all*
    // settings.
    IEnumerable<KeyValuePair<string, string>> configurationValues = builder.Build().AsEnumerable().ToList();

    // iterate through all configuration settings, look for tokens which represent environment variables (which match the
    // pattern %env-variable-name%) and replace the tokens with the environment variable value(s).
    foreach (KeyValuePair<string, string> keyValue in configurationValues)
    {
      if (!String.IsNullOrEmpty(keyValue.Value))
      {
        string newValue = Environment.ExpandEnvironmentVariables(keyValue.Value);
        
        // if the value has been changed, add it 
        if (newValue != keyValue.Value)
        {
          settings.Add(keyValue.Key, newValue);
        }
      }
    }

    builder.Add(new ExpandEnvironmentVariablesConfigurationSource(settings));

    return builder;
  }

  /// <summary>
  /// Add Blazor and Razor components support (server and webassembly)
  /// </summary>
  /// <param name="services"></param>
  /// <returns></returns>
  public static IServiceCollection AddBlazor(this IServiceCollection services)
  {
    services.AddRazorComponents()
      .AddInteractiveServerComponents()
      .AddInteractiveWebAssemblyComponents();
    //AddHubOptions()

    // Experimental.  Accompanying code (commented out) is Nucleus.Extensions\BlazorExtensions.cs
    // add IActionResultExecutor for Nucleus.Extensions.BlazorExtensions.ComponentView
    // services.AddScoped<IActionResultExecutor<ComponentViewResult>, ComponentViewResultExecutor>();

    return services;
  }

  public static IEndpointRouteBuilder UseBlazor<T>(this IApplicationBuilder app, IWebHostEnvironment env, IEndpointRouteBuilder routes)
  {
    if (env.IsDevelopment())
    {
      app.UseWebAssemblyDebugging();

      // Disable WebAssembly "hot reload", because it doesn't work with dynamically loaded Web Assemblies which are part of a Nucleus extension.  Any value that is
      // not "debug" will disable wasm "hot reload".  This only affects Nucleus when debugging.

      // Code reference: https://github.com/dotnet/aspnetcore/blob/main/src/Components/WebAssembly/Server/src/ComponentsWebAssemblyApplicationBuilderExtensions.cs
      System.Environment.SetEnvironmentVariable("DOTNET_MODIFIABLE_ASSEMBLIES", "Release");
    }

    // map razor/blazor components, add server render modes and webassembly render modes, add assemblies in the extensions folder/subfolders which
    // contain razor/blazor components
    routes.MapRazorComponents<T>()
      .AddInteractiveServerRenderMode()
      .AddInteractiveWebAssemblyRenderMode()

      // scan extensions which contain razor/blazor components for pages and map their endpoints.  Razor pages (which define their own routes)
      // are not expected to be a common use case, but there's no reason not to support them.
      .AddAdditionalAssemblies
      (
        AssemblyLoader.GetAssembliesImplementing<Microsoft.AspNetCore.Components.ComponentBase>(app.Logger())
          .Where(assembly => assembly.Location.StartsWith(FolderOptions.GetExtensionsFolderStatic(false)))
          .ToArray()
      );

    return routes;
  }

  /// <summary>
  /// Add static file paths for the extensions, resources, shared and areas folders.
  /// </summary>
  /// <param name="app"></param>
  /// <param name="env"></param>
  /// <returns></returns>
  public static IApplicationBuilder UseStaticFilePaths(this IApplicationBuilder app, IWebHostEnvironment env)
  {
    List<IFileProvider> providers = [];

    foreach (string folderName in Nucleus.Abstractions.Models.Configuration.FolderOptions.ALLOWED_STATICFILE_PATHS)
    {
      string path = Nucleus.Abstractions.Models.Configuration.FolderOptions.NormalizePath(System.IO.Path.Combine(env.ContentRootPath, folderName));

      if (System.IO.Directory.Exists(path))
      {
        app.Logger()?.LogInformation("Adding static file path: [{path}]", "/" + folderName);
        IFileProvider fileProvider = new PhysicalFileProvider(path);
        
        app.UseStaticFiles(new StaticFileOptions
        {
          FileProvider = fileProvider,
          RequestPath = "/" + folderName,
          OnPrepareResponse = context =>
          {
            // Add charset=utf-8 to content-type for text content if it is not already present
            if ((context.Context.Response.ContentType.StartsWith("text/") || context.Context.Response.ContentType.StartsWith("application/javascript")) && !context.Context.Response.ContentType.Contains("utf-8", StringComparison.OrdinalIgnoreCase))
            {
              context.Context.Response.ContentType += "; charset=utf-8";
            }

            // Cache static content for 30 days
            context.Context.Response.GetTypedHeaders().CacheControl = STATIC_FILES_CACHE_CONTROL;
          }
        });

        providers.Add(fileProvider);
      }
    }

    if (env.ContentRootFileProvider is CompositeFileProvider compositeFileProvider)
    {
      providers.InsertRange(0, compositeFileProvider.FileProviders);
    }
    else
    {
      providers.Insert(0, env.ContentRootFileProvider);
    }

    env.ContentRootFileProvider = new CompositeFileProvider(providers);

    return app;
  }

  /// <summary>
  /// Use the specified Nucleus control panel.
  /// </summary>
  /// <remarks>
  /// If the name is an empty string, the admin UI is not rendered. If the specified control panel name is not found, the default control panel is used.
  /// </remarks>
  /// <param name="app"></param>
  /// <param name="name"></param>
  public static IApplicationBuilder UseControlPanel(this IApplicationBuilder app, string name)
  {
    Application appData = app.ApplicationServices.GetService<Application>();

    if (name == "")
    {
      appData.SetControlPanelUri("");
    }
    else
    {
      IEnumerable<ControlPanelAttribute> panels = AssemblyLoader.GetAssembliesWithAttribute<ControlPanelAttribute>()
        .Select(assembly => assembly.GetCustomAttribute<ControlPanelAttribute>());

      if (!panels.Any())
      {
        // there are no control panel implementations
        appData.SetControlPanelUri("");
      }
      else if (panels.Count() == 1)
      {
        // use the one available control panel
        appData.SetControlPanelUri(panels.First().Uri);
      }
      else
      {
        // more than one control panel is available. Use the selected control panel if found, or use the default if not found.    
        appData.SetControlPanelUri(panels
          .Where(panel => !String.IsNullOrEmpty(name) && panel.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
          .FirstOrDefault()
          ?.Uri);
      }
    }

    return app;
  }

  public class ConfigureStoreOptions : IPostConfigureOptions<StoreOptions>
  {
    public void PostConfigure(string name, StoreOptions options)
    {
      // Add default value if config contains no values
      if (options.Stores.Count == 0)
      {
        options.Stores.Add(Store.Default);
      }

      // ensure that baseuri has a trailing slash, remove leading slashes from relative paths, ensure relative paths end with a slash.  This 
      // is required because the System.Uri constructors 
      foreach (Store store in options.Stores)
      {
        if (!store.BaseUrl.EndsWith('/'))
        {
          store.BaseUrl += "/";
        }

        if (!store.APIPath.EndsWith('/'))
        {
          store.APIPath += "/";
        }

        if (!store.ViewerPath.EndsWith('/'))
        {
          store.ViewerPath += "/";
        }

        store.APIPath = store.APIPath.TrimStart(['/']);
        store.ViewerPath = store.ViewerPath.TrimStart(['/']);
      }
    }
  }

  public class ConfigureFolderOptions : IPostConfigureOptions<FolderOptions>
  {
    public ConfigureFolderOptions()
    {

    }

    public void PostConfigure(string name, FolderOptions options)
    {
      try
      {
        options.SetDefaultDataFolder(true);
      }
      catch (System.UnauthorizedAccessException)
      {
        // file permissions error.  Ignore so that the install wizard can report the permissions error when it 
        // does config checking.
      }
    }
  }
}

