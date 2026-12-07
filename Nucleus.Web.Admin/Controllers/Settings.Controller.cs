using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.Authorization;
using Nucleus.ViewFeatures;
using Nucleus.Web.Admin.ViewModels;
using System.Reflection;

namespace Nucleus.Web.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
public class SettingsController : Controller
{
  private IExtensionManager ExtensionManager { get; }

  private IEnumerable<System.Type> ControllerTypes { get; }

  private IAssemblyLoader AssemblyLoader { get; }

  private readonly static List<ManageIcon> SITE_STANDARD_ICONS =
  [
    new("System Administrators", "System Administrators", "Create and manage System Administrator users.  System Administrator users can manage all features of all sites.", "~/Admin/SystemAdministrators/Index", "A", "&#xef3d;", "SysAdminsIcon"),
    new("Site Groups", "Site Groups", "Create and manage sites groups.  Sites can be added to a site group to share users, roles and other data.", "~/Admin/SiteGroups/Index", "G", "&#xe051;", "SiteGroupsIcon"),
    new("Sites", "Sites", "Create and manage sites.", "~/Admin/Sites/Index", "S", "&#xe051;", "SitesIcon"),
    new("Scheduler", "Scheduler", "Create and manage scheduled tasks.", "~/Admin/ScheduledTasks/Index", "T", "&#xe8b5;", "ScheduledTasksIcon"),
    new("API Keys", "API Keys", "Create and manage scheduled API keys.", "~/Admin/ApiKeys/Index", "K", "&#xf1b7;", "ApiKeysIcon")
  ];

  private static Dictionary<string, IEnumerable<ControlPanelExtensionDefinition>> ControlPanelExtensionsCache { get; set; }

  public SettingsController(IExtensionManager extensionManager, IAssemblyLoader assemblyLoader)
  {
    this.ExtensionManager = extensionManager;

    this.AssemblyLoader = assemblyLoader;
    this.ControllerTypes = this.AssemblyLoader.GetTypes<Controller>();
  }

  /// <summary>
  /// Display the "settings" admin page
  /// </summary>
  [HttpGet]
  public async Task<ActionResult> Index()
  {
    ViewModels.Settings viewModel = new()
    {
      Icons = await BuildIcons()
    };

    return View("Index", viewModel);
  }

  /// <summary>
  /// Display a control panel extension
  /// </summary>
  [HttpGet]
  public async Task<ActionResult> View(Guid id)
  {
    ViewModels.Settings viewModel = new();

    viewModel.ControlPanelExtension = ControlPanelExtensionsCache.SelectMany(item => item.Value)
      .Where(extension => extension.Id == id && HasEditPermission(extension))
      .FirstOrDefault();

    if (viewModel.ControlPanelExtension == null)
    {
      return BadRequest();
    }

    return View("_ControlPanelExtension", viewModel);
  }

  private async Task<IEnumerable<KeyValuePair<string, IEnumerable<ManageIcon>>>> BuildIcons()
  {
    // add standard icons. We use @ as the key and check for it in the view to suppress display of a heading 
    Dictionary<string, IEnumerable<ManageIcon>> standardIcons = [];
    standardIcons.Add("@", SITE_STANDARD_ICONS);

    // merge the standard icons and control panel extensions 
    return standardIcons.Concat(await BuildControlPanelIcons());
  }

  /// <summary>
  /// Return a list of installed control panel extensions, grouped by category and sorted by friendly name. 
  /// </summary>
  /// <returns></returns>
  /// <remarks>
  /// Control panel extensions can appear in multiple categories
  /// </remarks>
  private async Task<Dictionary<string, IEnumerable<ControlPanelExtensionDefinition>>> BuildControlPanelExtensionsCache()
  {
    IEnumerable<ControlPanelExtensionDefinition> extensions = (await this.ExtensionManager.ListControlPanelExtensions(ControlPanelExtensionDefinition.ControlPanelExtensionScopes.Global))
      .OrderBy(extension => extension.FriendlyName);

    // get a list of distinct category names from installed control panel extensions. We use this to group control panel extensions
    // into categories - control panel extensions can appear in multiple categories. 
    IEnumerable<string> categories = extensions
      .SelectMany(controlPanelExtension => String.IsNullOrEmpty(controlPanelExtension.Categories) ? [""] : controlPanelExtension.Categories.Split(','))
      .Distinct()
      .OrderBy(category => category);

    // generate a list of ManageIcon instance for control panel extensions, grouped by category and sorted by friendly name (title).
    return
      categories.ToDictionary
      (
        category => category,
        category =>
          (IEnumerable<ControlPanelExtensionDefinition>)extensions
            .Where(extension => (extension.Categories ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(category))
            .Where(extension => !String.IsNullOrEmpty(extension.FriendlyName))
            .OrderBy(module => module.FriendlyName ?? "")
      );
  }

  /// <summary>
  /// Return a list of icons for installed control panel extensions, grouped by category and sorted by friendly name. 
  /// </summary>
  /// <returns></returns>
  /// <remarks>
  /// Control panel extensions can appear in multiple categories
  /// </remarks>
  private async Task<Dictionary<string, IEnumerable<ManageIcon>>> BuildControlPanelIcons()
  {
    // lazy-load the control panel categories and extensions and cache the result in a static variable so we only
    // build it once per application lifetime. 
    if (ControlPanelExtensionsCache == null)
    {
      ControlPanelExtensionsCache = await BuildControlPanelExtensionsCache();
    }

    // Check the user has edit permission for each control panel item and generate a grouped list of ManageIcon instance for
    // control panel extensions. Items in ControlPanelExtensionsCache are already grouped by category and sorted by friendly
    // name (title).
    return
      ControlPanelExtensionsCache.ToDictionary
      (
        item => item.Key,
        item => item.Value
            .Where(extension => HasEditPermission(extension))
            .Select(extension => new ManageIcon(extension.FriendlyName, extension.FriendlyName, extension.Description, Url.AreaAction("View", "Settings", "Admin", new { id = extension.Id }), @extension.FriendlyName[..1], extension.Icon, "ExtensionIcon"))
      );
  }

  /// <summary>
  /// Return whether the current user has edit permission (is a system administrator) for the specified control panel extension.
  /// </summary>
  /// <param name="controlPanelExtension"></param>
  /// <returns></returns>
  /// <remarks>
  /// This function checks for a null result from GetType() because if the control panel extension is installed but the 
  /// controller class is not found or there is a mistake in the manifest (package.xml), we don't want to throw an exception, 
  /// we just want to return false and not display the extension.
  /// </remarks>
  private Boolean HasEditPermission(ControlPanelExtensionDefinition controlPanelExtension)
  {
    Type controllerType = GetType(controlPanelExtension);
    return controllerType != null && User.IsSystemAdministrator();
  }

  /// <summary>
  /// Return the controller type for the specified control panel extension, or null if the controller type is not found.
  /// </summary>
  /// <param name="controlPanelExtension"></param>
  /// <returns></returns>
  /// <remarks>
  /// This function looks for controller types with the same name and extension name as the control panel extension.  We have to 
  /// do it this way because controlPanelExtension.ControllerName is actually a route value, not a fully-qualified type name.
  /// </remarks>
  private Type GetType(ControlPanelExtensionDefinition controlPanelExtension)
  {
    return this.ControllerTypes
      .Where(type => ControllerNameIs(type, controlPanelExtension.ControllerName) && ExtensionNameIs(type, controlPanelExtension.ExtensionName))
      .FirstOrDefault();
  }

  /// <summary>
  /// Return whether the specified type's name matches the specified controller name.
  /// </summary>
  /// <param name="type"></param>
  /// <param name="controllerName"></param>
  /// <returns></returns>
  /// <remarks>
  /// By convention, controller class names end with "Controller" but are generally specified without the "Controller" suffix,
  /// so we check for either the controller name as specified, or with a "Controller" suffix.
  /// </remarks>
  private static Boolean ControllerNameIs(Type type, string controllerName)
  {
    return type.Name == controllerName || type.Name == controllerName + "Controller";
  }

  /// <summary>
  /// Return whether the specified type has an Extension attribute with a matching extension name.
  /// </summary>
  /// <param name="type"></param>
  /// <param name="extensionName"></param>
  /// <returns></returns>
  private static Boolean ExtensionNameIs(Type type, string extensionName)
  {
    ExtensionAttribute extensionAttribute = type.GetCustomAttribute<ExtensionAttribute>(false);
    return extensionAttribute?.RouteValue == extensionName;
  }
}
