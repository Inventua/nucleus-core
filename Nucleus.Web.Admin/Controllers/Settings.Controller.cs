using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.Controllers;

	[Area("Admin")]
	[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
	public class SettingsController : Controller
	{
		private IExtensionManager ExtensionManager { get; }
  
  private IWebHostEnvironment WebHostEnvironment {get;}

		public SettingsController(IWebHostEnvironment webHostEnvironment, IExtensionManager extensionManager)
		{
			this.WebHostEnvironment = webHostEnvironment;
			this.ExtensionManager = extensionManager;
  }

		/// <summary>
		/// Display the "settings" admin page
		/// </summary>
		[HttpGet]
		public async Task<ActionResult> Index()
		{
      IEnumerable<ControlPanelExtensionDefinition> extensions = (await this.ExtensionManager.ListControlPanelExtensions(ControlPanelExtensionDefinition.ControlPanelExtensionScopes.Global))
        .OrderBy(extension => extension.FriendlyName); 

      ViewModels.Settings viewModel = new()
			{
				Extensions = extensions,
        GroupedExtensions = GroupControlPanelExtensionDefinitions(extensions)
      };

			return View("Index", viewModel);
		}

  /// <summary>
  /// Display a control panel extension
  /// </summary>
  [HttpGet]
  public async Task<ActionResult> View(Guid id)
  {
    ViewModels.Settings viewModel = new()
    {
      Extensions = (await this.ExtensionManager.ListControlPanelExtensions(ControlPanelExtensionDefinition.ControlPanelExtensionScopes.Global))
        .OrderBy(extension => extension.FriendlyName)
    };

    viewModel.ControlPanelExtension = viewModel.Extensions.Where(ext => ext.Id == id).FirstOrDefault();

    if (viewModel.ControlPanelExtension == null)
    {
      return BadRequest();
    }

    return View("_ControlPanelExtension", viewModel);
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
