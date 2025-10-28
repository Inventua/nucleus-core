using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.Controllers
{
	[Area("Admin")]
	[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
	public class SiteGroupsController : Controller
	{
		private ILogger<SiteGroupsController> Logger { get; }
		private ISiteGroupManager SiteGroupManager { get; }
		private ISiteManager SiteManager { get; }

		private Context Context { get; }

		public SiteGroupsController(Context context, ILogger<SiteGroupsController> logger, ISiteGroupManager siteGroupManager, ISiteManager siteManager)
		{
			this.Context = context;
			this.Logger = logger;
			this.SiteGroupManager = siteGroupManager;
			this.SiteManager = siteManager;
		}

		/// <summary>
		/// Display the site group editor
		/// </summary>
		/// <returns></returns>
		[HttpGet]
		public async Task<ActionResult> Index()
		{
			return View("Index", await BuildViewModel());
		}

		/// <summary>
		/// Display the site group list
		/// </summary>
		/// <returns></returns>
		[HttpPost]
		public async Task<ActionResult> List(ViewModels.SiteGroupIndex viewModel)
		{
			return View("_SiteGroupsList", await BuildViewModel(viewModel));
		}


		/// <summary>
		/// Display the user editor
		/// </summary>
		/// <returns></returns>
		[HttpGet]
		public async Task<ActionResult> Editor(Guid id)
		{
			ViewModels.SiteGroupEditor viewModel;
			
			viewModel = await BuildViewModel(id == Guid.Empty ? await this.SiteGroupManager.CreateNew() : await this.SiteGroupManager.Get(id));
			
			return View("Editor", viewModel);
		}

		[HttpPost]
		public async Task<ActionResult> AddSiteGroup()
		{
			return View("Editor", await BuildViewModel(new SiteGroup()));
		}

		[HttpPost]
		public async Task<ActionResult> Save(ViewModels.SiteGroupEditor viewModel)
		{
			ControllerContext.ModelState.RemoveAll<ViewModels.SiteGroupEditor>( viewModel => viewModel.SiteGroup.PrimarySite);

			if (!ControllerContext.ModelState.IsValid)
			{
				return BadRequest(ControllerContext.ModelState);
			}

      // compensate for MVC deserialization behavior, which creates an empty object when no selection is made in a dropdown
      if (viewModel.SiteGroup.PrimarySite.Id == Guid.Empty)
      {
        viewModel.SiteGroup.PrimarySite = null;
      }

      try
			{
				await this.SiteGroupManager.Save(viewModel.SiteGroup);
			}
			catch (Exception e)
			{
				if (e.Message.Contains("UNIQUE constraint failed: SiteGroups.PrimarySiteId", StringComparison.OrdinalIgnoreCase))
				{
					return Conflict("The primary site that you have selected is already in use by another site group.");
				}
				else
				{
					throw;
				}
			}
			return View("Index", await BuildViewModel());
		}

		[HttpPost]
		public async Task<ActionResult> DeleteSiteGroup(ViewModels.SiteGroupEditor viewModel)
		{
			await this.SiteGroupManager.Delete(viewModel.SiteGroup);
			return View("Index", await BuildViewModel());
		}

		private async Task<ViewModels.SiteGroupIndex> BuildViewModel()
		{
			return await BuildViewModel(new ViewModels.SiteGroupIndex());
		}

		private async Task<ViewModels.SiteGroupIndex> BuildViewModel(ViewModels.SiteGroupIndex viewModel)
		{						
			viewModel.SiteGroups = await this.SiteGroupManager.List(viewModel.SiteGroups);
			
			return viewModel;
		}

		private async Task<ViewModels.SiteGroupEditor> BuildViewModel(SiteGroup siteGroup)
		{
			ViewModels.SiteGroupEditor viewModel = new();

			viewModel.SiteGroup = siteGroup;

      List<SiteGroup> groups = await this.SiteGroupManager.List();

      // only allow a site to be selected if
      // - the site is not assigned to a group (no recursive site groups)
      // - no other groups have the site assigned as their primary
      viewModel.Sites = (await this.SiteManager.List())
        .Where(site => site.SiteGroup == null)
        .Where(site => !groups.Any(group => group.PrimarySite?.Id == site.Id))
        .ToList();

			return viewModel;
		}
	}
}
