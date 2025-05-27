using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Extensions;

namespace Nucleus.LoadBalancing.Controllers;

[Extension("LoadBalancing")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
public class SettingsController : Controller
{
  private LoadBalancingManager LoadBalancingManager { get; }
  private IApiKeyManager ApiKeyManager { get; }

  private CacheUpdateBroadcaster CacheUpdateBroadcaster { get; }

  public SettingsController(LoadBalancingManager loadBalancingManager, IApiKeyManager apiKeyManager, CacheUpdateBroadcaster cacheUpdateBroadcaster)
  {
    this.LoadBalancingManager = loadBalancingManager;
    this.ApiKeyManager = apiKeyManager;
    this.CacheUpdateBroadcaster = cacheUpdateBroadcaster;
  }

  /// <summary>
  /// Display the settings user interface.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpGet]
  [HttpPost]
  public async Task <ActionResult> Settings(ViewModels.Settings viewModel)
  {
    return View("Settings", await BuildSettingsViewModel(viewModel));
  }

  /// <summary>
  /// Save settings.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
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

  /// <summary>
  /// Send a test to the specified server to verify connectivity and the API key.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <param name="id"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> TestServer(ViewModels.Settings viewModel, Guid id)
  {
    Models.Server server = viewModel.Servers.Where(server => server.Id == id).FirstOrDefault();

    if (server == null)
    {
      return BadRequest();
    }
    else
    {
      server.ApiKey = await this.ApiKeyManager.Get(server.ApiKey.Id);

      if (string.IsNullOrEmpty(server.Name))
      {
        return this.PopupMessage("Error", "Please enter a server name.", ControllerExtensions.PopupIcons.Error);
      }
      else if (server.ApiKey == null)
      {
        return this.PopupMessage("Error", "No API key selected.", ControllerExtensions.PopupIcons.Error);
      }
      else
      {
        System.Net.Http.HttpResponseMessage response = await this.CacheUpdateBroadcaster.Verify(server);

        if (response.IsSuccessStatusCode)
        {
          return this.PopupMessage("Success", "Test successful.", ControllerExtensions.PopupIcons.Info);
        }
        else if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
          return this.PopupMessage("Error", "Invalid access key - scope does not contain 'load-balancing'.", ControllerExtensions.PopupIcons.Error);
        }
        else if (response.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
        {
          return this.PopupMessage("Success", "Test successful (this web server).", ControllerExtensions.PopupIcons.Info);
        }
        else if (response.StatusCode == System.Net.HttpStatusCode.MethodNotAllowed)
        {
          return this.PopupMessage("Error", $"Test failed [{response.ReasonPhrase}]. <p class='mt-2'>Is the load balancing extension installed on this {server.Name}?</p>", ControllerExtensions.PopupIcons.Error);
        }
        else
        {
          return this.PopupMessage("Error", response.ReasonPhrase, ControllerExtensions.PopupIcons.Error);
        }
      }
    }
  }

  private async Task <ViewModels.Settings> BuildSettingsViewModel(ViewModels.Settings viewModel)
  {
    if (viewModel == null)
    {
      viewModel = new();
    }

    viewModel.ApiKeys = await this.ApiKeyManager.List();

    viewModel.Servers = [];

    // copy the servers to viewModel.Servers rather than assigning the result of .ListServers so that when we add extra 
    // empty servers, they are not added to the cache.
    viewModel.Servers.AddRange(await this.LoadBalancingManager.ListServers());

    // add extra empty servers so that the user can add new entries
    viewModel.Servers.AddRange([new() { Id = Guid.NewGuid() }, new() { Id = Guid.NewGuid() }, new() { Id = Guid.NewGuid() }]);

    return viewModel;
  }
}