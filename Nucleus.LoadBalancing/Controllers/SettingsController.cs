using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;

namespace Nucleus.LoadBalancing.Controllers;

[Extension("LoadBalancing")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
public class SettingsController : Controller
{
  private LoadBalancingManager LoadBalancingManager { get; }
  private IApiKeyManager ApiKeyManager { get; }

  public SettingsController(LoadBalancingManager loadBalancingManager, IApiKeyManager apiKeyManager)
  {
    this.LoadBalancingManager = loadBalancingManager;
    this.ApiKeyManager = apiKeyManager;
  }

  [HttpGet]
  [HttpPost]
  public async Task <ActionResult> Settings(ViewModels.Settings viewModel)
  {
    return View("Settings", await BuildSettingsViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> SaveSettings(ViewModels.Settings viewModel)
  {
    foreach (Models.Server server in viewModel.Servers.Where(server => !String.IsNullOrEmpty(server.Name)))
    {
      if (server.ApiKey.Id == Guid.Empty)
      {
        // create a new Api Key
        server.ApiKey = await this.ApiKeyManager.CreateNew();
        server.ApiKey.Name = $"API Key for load balancing - server '{server.Name}'";
        server.ApiKey.Scope = "load-balancing";
        server.ApiKey.Notes = "This API Key was automatically created by the Load Balancing Control Panel.";

        await this.ApiKeyManager.Save(server.ApiKey);
      }
    }

    await this.LoadBalancingManager.SaveServers(viewModel.Servers.Where(server => !String.IsNullOrEmpty(server.Name)).ToList());

    return Ok();
  }

  private async Task <ViewModels.Settings> BuildSettingsViewModel(ViewModels.Settings viewModel)
  {
    if (viewModel == null)
    {
      viewModel = new();
    }

    viewModel.Servers = await this.LoadBalancingManager.ListServers();
    viewModel.ApiKeys = await this.ApiKeyManager.List();

    // add extra empty servers so that the user can add new entries
    viewModel.Servers.AddRange([new(), new(), new(), new(),]);

    return viewModel;
  }
}