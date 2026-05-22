using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.Authorization;

namespace Nucleus.Web.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
public class ManageController : Controller
{
  private IExtensionManager ExtensionManager { get; }
  private Context Context { get; }

  private IEnumerable<System.Type> ControllerTypes { get; }
  private IAssemblyLoader AssemblyLoader { get; }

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

    viewModel.ControlPanelExtension = viewModel.Extensions.Where(ext => ext.Id == id).FirstOrDefault();

    if (viewModel.ControlPanelExtension == null)
    {
      return BadRequest();
    }

    return View("_ControlPanelExtension", viewModel);
  }

  private async Task<ViewModels.Manage> BuildViewModel()
  {
    IEnumerable<ControlPanelExtensionDefinition> extensions = (await this.ExtensionManager.ListControlPanelExtensions(ControlPanelExtensionDefinition.ControlPanelExtensionScopes.Site))
        .Where(extension => User.HasEditPermission(this.Context.Site, extension, GetType(extension)))
        .OrderBy(extension => extension.FriendlyName);

    return new ViewModels.Manage()
    {
      SiteGroup = this.Context.Site.SiteGroup,
      Extensions = extensions,
      GroupedExtensions = GroupControlPanelExtensionDefinitions(extensions)
    };
  }

  private Type GetType(ControlPanelExtensionDefinition controlPanelExtension)
  {
    // Look for controller types with the same name and extension name as the control panel extension.  We have to do it this way
    // because controlPanelExtension.ControllerName is actually a route value, not a fully-qualified type name.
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
    ExtensionAttribute extensionAttribute = type.GetCustomAttributes(typeof(ExtensionAttribute), false).FirstOrDefault() as ExtensionAttribute;
    if (extensionAttribute != null)
    {
      return extensionAttribute.RouteValue == extensionName;
    }
    return false;
  }

  private IEnumerable<KeyValuePair<string, IOrderedEnumerable<ControlPanelExtensionDefinition>>> GroupControlPanelExtensionDefinitions(IEnumerable<ControlPanelExtensionDefinition> controlPanelExtensions)
  {
    List<SelectListItem> results = [];

    // get a list of distinct category names
    IEnumerable<string> controlPanelExtensionCategories = controlPanelExtensions
      .SelectMany(controlPanelExtension => String.IsNullOrEmpty(controlPanelExtension.Categories) ? [""] : controlPanelExtension.Categories.Split(','))
      .Distinct()
      .OrderBy(category => category);

    // create a keyed list of SelectListGroup items for each category.  This is so that we can assign each module in the same category to the same 
    // SelectListGroup object. 
    Dictionary<string, SelectListGroup> selectListGroups =
      controlPanelExtensionCategories.ToDictionary(category => category, category => new SelectListGroup() { Name = category });

    // get a list of modules for each control panel extension.  Control panel extensions can appear in more than one category.
    Dictionary<string, IOrderedEnumerable<ControlPanelExtensionDefinition>> categories = controlPanelExtensionCategories
      .ToDictionary
      (
        category => category,
        category =>
          controlPanelExtensions
            .Where(module => (module.Categories ?? "").Split(',').Contains(category))
            .OrderBy(module => module.FriendlyName ?? "")
      );

    return categories;
  }
}
