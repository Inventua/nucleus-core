using AngleSharp.Common;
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
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
public class ManageController : Controller
{
  private IExtensionManager ExtensionManager { get; }
  private Context Context { get; }

  private IEnumerable<System.Type> ControllerTypes { get; }
  private IAssemblyLoader AssemblyLoader { get; }

  private readonly static List<ManageIcon> SITE_SECURITY_ICONS = 
  [
    new("Users", "Users", "Create and Manage user accounts, profile settings and user role assignments.", "~/Admin/Users/Index", "U", "&#xf02e;", "UsersIcon"),
    new ("Role Groups", "Role Groups", "Create and Manage Role Groups.", "~/Admin/RoleGroups/Index", "G", "&#xf233;", "RoleGroupsIcon"),
    new ("Roles", "Roles", "Create and Manage Security Roles.", "~/Admin/Roles/Index", "R", "&#xe7ef;", "UsersIcon")
  ];

  private readonly static List<ManageIcon> SITE_STANDARD_ICONS =
  [
    new("Site", "Site", "Manage settings for the current site.", "~/Admin/Sites/EditCurrentSite", "S", "&#xe051;", "SiteIcon"),
    new("Communications Settings", "Communications Settings", "Manage email and SMS settings.", "~/Admin/MailSettings/Index", "M", "&#xe158;", "MailSettingsIcon"),

    new("Mail Templates", "Mail Templates", "Manage email templates for the current site.", "~/Admin/MailTemplates/Index", "M", "&#xe0be;", "MailIcon"),
    new("Files", "Files", "Manage file system providers, folders and files.", "~/Admin/FileSystem/Index", "F", "&#xe2c7;", "FilesIcon"),

    new("Lists", "Lists", "Create and Manage Lists, which can be used by modules or other parts of the system.", "~/Admin/Lists/Index", "L", "&#xe7ef;", "ListsIcon"),
    new("Search Settings", "Search Settings", "Manage search settings.", "~/Admin/SearchSettings/Settings", "R", "&#xe8b6;", "SearchSettingsIcon")
  ];

  private static Dictionary<string, IEnumerable<ControlPanelExtensionDefinition>> ControlPanelExtensionsCache { get; set; }

  public ManageController(Context context, IExtensionManager extensionManager, IAssemblyLoader assemblyLoader)
  {
    this.Context = context;
    this.ExtensionManager = extensionManager;
    this.AssemblyLoader = assemblyLoader;
    this.ControllerTypes = this.AssemblyLoader.GetTypes<Controller>();
  }

  /// <summary>
  /// Display the "manage" admin page
  /// </summary>
  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Index", await BuildViewModel());
  }

  /// <summary>
  /// Display a control panel extension
  /// </summary>
  [HttpGet]
  public async Task<ActionResult> View(Guid id)
  {
    ViewModels.Manage viewModel = await BuildViewModel();

    viewModel.ControlPanelExtension = ControlPanelExtensionsCache.SelectMany(item => item.Value)
       .Where(extension => extension.Id == id && HasEditPermission(extension))
       .FirstOrDefault();

    if (viewModel.ControlPanelExtension == null)
    {
      return BadRequest();
    }

    return View("_ControlPanelExtension", viewModel);
  }

  private async Task<ViewModels.Manage> BuildViewModel()
  {    
    return new ViewModels.Manage()
    {
      SiteGroup = this.Context.Site.SiteGroup,
      Icons = await BuildIcons()
    };
  }

  private IEnumerable<ManageIcon> BuildStandardIcons()
  {
    return this.Context.Site.SiteGroup == null ? SITE_SECURITY_ICONS.Concat(SITE_STANDARD_ICONS) : SITE_STANDARD_ICONS;     
  }

  private async Task< IEnumerable<KeyValuePair<string, IEnumerable<ManageIcon>>>> BuildIcons()
  {
    // add standard icons. We use @ as the key and check for it in the view to suppress display of a heading 
    Dictionary<string, IEnumerable<ManageIcon>> standardIcons = [];
    standardIcons.Add("@", BuildStandardIcons());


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
    IEnumerable<ControlPanelExtensionDefinition> extensions = (await this.ExtensionManager.ListControlPanelExtensions(ControlPanelExtensionDefinition.ControlPanelExtensionScopes.Site))
      .OrderBy(extension => extension.FriendlyName);

    // get a list of distinct category names from installed control panel extensions. We use this to group control panel extensions
    // into categories - control panel extensions can appear in multiple categories. 
    IEnumerable<string> categories = extensions
      .SelectMany(controlPanelExtension => String.IsNullOrEmpty(controlPanelExtension.Categories) ? [""] : controlPanelExtension.Categories.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
      .Distinct()
      .OrderBy(category => category);

    // generate a list of ManageIcon instance for control panel extensions, grouped by category and sorted by friendly name (title).
    return
      categories.ToDictionary
      (
        category => category,
        category =>
          (IEnumerable<ControlPanelExtensionDefinition>)extensions
            .Where(extension => (extension.Categories ?? "").Split(',').Contains(category))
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
  private async Task< Dictionary<string, IEnumerable<ManageIcon>>> BuildControlPanelIcons()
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
            .Select(extension => new ManageIcon(extension.FriendlyName, extension.FriendlyName, extension.Description, Url.AreaAction("View", "Manage", "Admin", new { id = extension.Id }), @extension.FriendlyName[..1], extension.Icon, "ExtensionIcon"))
      );
  }

  /// <summary>
  /// Return whether the current user has edit permission for the specified control panel extension.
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
    return controllerType != null && User.HasEditPermission(this.Context.Site, controlPanelExtension, controllerType);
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
