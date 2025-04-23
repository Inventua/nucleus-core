using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Controllers.Admin
{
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
			ViewModels.Admin.Settings viewModel = new()
			{
				IsDevelopment = this.WebHostEnvironment.EnvironmentName == Microsoft.Extensions.Hosting.Environments.Development,
				Extensions = await this.ExtensionManager.ListControlPanelExtensions(ControlPanelExtensionDefinition.ControlPanelExtensionScopes.Global)
			};

			return View("Index", viewModel);
		}

    /// <summary>
    /// Display a control panel extension
    /// </summary>
    [HttpGet]
    public async Task<ActionResult> View(Guid id)
    {
      ViewModels.Admin.Settings viewModel = new()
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
  }
}
